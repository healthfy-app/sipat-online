using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// The buyer pays the order with a card typed on the site. The card itself never comes here: the browser hands it to the
/// gateway and brings its token. The price is the order's, never the page's. The try is kept before the card is charged, so
/// that two clicks charge once and an answer that is lost is still asked about; and the order is paid only when the
/// gateway, asked again, says so.
/// </summary>
public sealed class PayByCard(ISiteOrderStore orders, ISiteOrderTickets tickets, IPaymentGateway gateway, LastCharge last, ICardAttempts attempts,
    ICardCeiling ceiling)
    : IUseCase<PayByCardCommand, SiteOrderView>
{
    /// <summary>How many cards one order may try: a typing mistake or two, and not a list of cards to test.</summary>
    public const int MostAttempts = 5;

    public async Task<Result<SiteOrderView>> HandleAsync(PayByCardCommand command, CancellationToken cancellationToken)
    {
        if (tickets.Read(command.Ticket) is not { } id || await orders.FindAsync(id, cancellationToken) is not { } found)
            return Result<SiteOrderView>.Failure(SiteOrderErrors.NotFound);
        if ((await gateway.StateAsync(cancellationToken)).Card is null) return Result<SiteOrderView>.Failure(CardErrors.Off);
        if (CardPayment.Of(command.Token, command.Address) is not { } card) return Result<SiteOrderView>.Failure(CardErrors.Invalid);

        var settled = await last.SettleAsync(found, cancellationToken);
        if (!settled.IsSuccess) return Result<SiteOrderView>.Failure(settled.Error);
        var order = settled.Value;
        if (order.Status != SiteOrderStatus.Pending) return Result<SiteOrderView>.Success(new SiteOrderView(command.Ticket!, order));

        var standing = await last.StandingAsync(order, cancellationToken);
        if (!standing.IsSuccess) return Result<SiteOrderView>.Failure(standing.Error);
        // a card already sent may yet be charged: this one waits for that answer instead of becoming a second charge
        if (standing.Value == ChargeStanding.Held) return Waiting(command.Ticket!, order);
        if (order.CardAttempts >= MostAttempts || gateway.NextCardCharge(order) is not { } charge)
            return Result<SiteOrderView>.Failure(CardErrors.Spent);
        if (!ceiling.TryTake(card.Address)) return Result<SiteOrderView>.Failure(CardErrors.Crowded);

        // from here on a buyer who closes the page stops nothing: the card is charged or it is not, and the order is told
        var whatever = CancellationToken.None;
        if (!await last.ClearAsync(order)) return Result<SiteOrderView>.Failure(BoletoErrors.Loose);
        // the Pix the buyer still holds must not be paid on top of the card: it is over before the card is touched
        if (standing.Value == ChargeStanding.Open)
        {
            var released = await last.ReleaseAsync(order, whatever);
            if (!released.IsSuccess) return Result<SiteOrderView>.Failure(released.Error);
            if (released.Value.Status != SiteOrderStatus.Pending) return Result<SiteOrderView>.Success(new SiteOrderView(command.Ticket!, released.Value));
            // the wait for the card's answer begins now, not before the Pix was given back
            charge = gateway.NextCardCharge(order) ?? charge;
        }

        // two clicks, two tabs: only the call that keeps the try goes on to charge the card
        if (!await attempts.BeginAsync(id, order.Charge?.Id, charge, MostAttempts, whatever)) return await OvertakenAsync(command.Ticket!, order, whatever);
        return await ChargeAsync(command.Ticket!, order with { Method = PaymentMethod.Card, Charge = charge, CardAttempts = order.CardAttempts + 1 }, card,
            whatever);
    }

    private async Task<Result<SiteOrderView>> ChargeAsync(string ticket, SiteOrder order, CardPayment card, CancellationToken cancellationToken)
    {
        var answer = await gateway.ChargeCardAsync(order, card, cancellationToken);
        if (answer.Outcome == CardOutcome.Refused)
        {
            await attempts.EndAsync(order.Id, order.Charge!.Id, cancellationToken);
            return Result<SiteOrderView>.Failure(CardErrors.Refused(answer.Refusal ?? CardRefusal.Declined));
        }

        // charged, or not known yet: what counts is what the gateway says when asked again, and a gateway away now is asked later
        var settled = await last.SettleAsync(order, cancellationToken);
        return settled.IsSuccess && settled.Value.Status != SiteOrderStatus.Pending
            ? Result<SiteOrderView>.Success(new SiteOrderView(ticket, settled.Value))
            : Waiting(ticket, order);
    }

    /// <summary>The order moved on while this call was at it: another click has the card, or the Pix was paid just before it was given back.</summary>
    private async Task<Result<SiteOrderView>> OvertakenAsync(string ticket, SiteOrder order, CancellationToken cancellationToken)
    {
        var settled = await last.SettleAsync(order, cancellationToken);
        return settled.IsSuccess && settled.Value.Status != SiteOrderStatus.Pending
            ? Result<SiteOrderView>.Success(new SiteOrderView(ticket, settled.Value))
            : Waiting(ticket, order);
    }

    /// <summary>The page waits for the answer of a card and asks again: there is nothing else to pay with in the meantime.</summary>
    private static Result<SiteOrderView> Waiting(string ticket, SiteOrder order) =>
        Result<SiteOrderView>.Success(new SiteOrderView(ticket, order, Confirming: true));
}
