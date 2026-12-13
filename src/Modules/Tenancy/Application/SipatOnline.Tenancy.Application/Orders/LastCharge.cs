using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// The last charge of an order, for whoever is about to make another: settled first, since it may have been paid in the
/// meantime; then where it stands; and taken back once another is in its place.
/// </summary>
public sealed class LastCharge(ISiteOrderStore orders, IPaymentGateway gateway, IUseCase<SettlePaymentCommand, bool> settle, TimeProvider clock)
{
    /// <summary>The order after its last charge was settled: paid in the meantime, it comes back paid.</summary>
    public async Task<Result<SiteOrder>> SettleAsync(SiteOrder order, CancellationToken cancellationToken)
    {
        if (order.Charge is not { } charge) return Result<SiteOrder>.Success(order);
        var settled = await settle.HandleAsync(new SettlePaymentCommand(charge.Id), cancellationToken);
        return settled.IsSuccess
            ? Result<SiteOrder>.Success(await orders.FindAsync(order.Id, cancellationToken) ?? order)
            : Result<SiteOrder>.Failure(settled.Error);
    }

    public async Task<Result<ChargeStanding>> StandingAsync(SiteOrder order, CancellationToken cancellationToken)
    {
        if (order.Charge is not { } charge) return Result<ChargeStanding>.Success(ChargeStanding.Over);
        var now = clock.GetUtcNow();
        // a Pix past its time is over even if the gateway still calls it waiting: the buyer holds a code that no bank takes
        if (!order.HasTypedCard && charge.Until <= now) return Result<ChargeStanding>.Success(ChargeStanding.Over);

        GatewayPayment? payment;
        try
        {
            payment = await gateway.FindAsync(charge.Id, cancellationToken);
        }
        catch (PaymentGatewayException)
        {
            return Result<ChargeStanding>.Failure(SiteOrderErrors.GatewayDown);
        }

        if (payment is { State: PaymentState.Ended or PaymentState.Returned }) return Result<ChargeStanding>.Success(ChargeStanding.Over);
        // a card the gateway has not heard of may still reach it while its answer is waited for; one it knows is held until it says how it ended
        if (order.HasTypedCard) return Result<ChargeStanding>.Success(payment is not null || charge.Until > now ? ChargeStanding.Held : ChargeStanding.Over);
        // unknown to the gateway, as after the operation changed the account: the buyer holds a code that is nobody's
        return Result<ChargeStanding>.Success(payment is null ? ChargeStanding.Over : ChargeStanding.Open);
    }

    /// <summary>Whether the order waits for the answer of a card, by the clock alone: the buyer's page asks it every few seconds.</summary>
    public bool AwaitsCard(SiteOrder order) =>
        order is { Status: SiteOrderStatus.Pending, HasTypedCard: true, Charge.Until: { } until } && until > clock.GetUtcNow();

    /// <summary>Takes back a charge that another one replaced. One that could not be taken back is still settled if somebody pays it.</summary>
    public async Task TakeBackAsync(string chargeId, CancellationToken cancellationToken)
    {
        try
        {
            await gateway.CancelAsync(chargeId, cancellationToken);
        }
        catch (PaymentGatewayException)
        {
            // the gateway's client logs it; the buyer already has the charge that took its place
        }
    }
}
