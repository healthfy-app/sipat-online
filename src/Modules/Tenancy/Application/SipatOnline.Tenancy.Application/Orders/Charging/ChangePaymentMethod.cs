using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Orders.Charging;

/// <summary>
/// Another way to pay the same order, or a new charge in the place of one that can no longer be paid. A charge paid in the
/// meantime settles the order instead. A Pix or a card's page that still could be paid is taken back once the new charge
/// exists, so a gateway that fails halfway does not leave the buyer without a way to pay. A boleto is paid for weeks, by
/// whoever it was sent to: it is taken back first, and without that nothing takes its place. While a card is being looked at
/// by the gateway, nothing else is charged.
/// </summary>
public sealed class ChangePaymentMethod(ISiteOrderStore orders, ISiteOrderTickets tickets, IPaymentGateway gateway, LastCharge last, NextCharge next)
    : IUseCase<ChangePaymentMethodCommand, SiteOrderView>
{
    public async Task<Result<SiteOrderView>> HandleAsync(ChangePaymentMethodCommand command, CancellationToken cancellationToken)
    {
        if (tickets.Read(command.Ticket) is not { } id || await orders.FindAsync(id, cancellationToken) is not { } found) return SiteOrderErrors.NotFound;
        var chosen = await ChosenAsync(command.Method, cancellationToken);
        if (!chosen.IsSuccess) return chosen.Error;
        var settled = await last.SettleAsync(found, cancellationToken);
        if (!settled.IsSuccess) return settled.Error;
        var (order, method) = (settled.Value, chosen.Value);
        if (order.Status != SiteOrderStatus.Pending) return AsItIs(command, order);

        var standing = await last.StandingAsync(order, cancellationToken);
        if (!standing.IsSuccess) return standing.Error;
        return standing.Value switch
        {
            ChargeStanding.Held => SiteOrderErrors.CardChecking,
            ChargeStanding.Open when order.Method == method => AsItIs(command, order),
            ChargeStanding.Open when order.Charge is { Boleto: not null } => await ReplaceBoletoAsync(command, order, method, cancellationToken),
            ChargeStanding.Open => await ReplaceAsync(command, order, method, cancellationToken),
            _ => await next.MakeAsync(command.Ticket!, order, method, command.Address, cancellationToken),
        };
    }

    private static Result<SiteOrderView> AsItIs(ChangePaymentMethodCommand command, SiteOrder order) =>
        Result<SiteOrderView>.Success(new SiteOrderView(command.Ticket!, order));

    /// <summary>The way to pay that was asked for, when the site takes it now.</summary>
    private async Task<Result<PaymentMethod>> ChosenAsync(string? method, CancellationToken cancellationToken)
    {
        var state = await gateway.StateAsync(cancellationToken);
        if (!state.On) return SiteOrderErrors.PaymentsOff;
        return Choice.Of<PaymentMethod>(method) is { } chosen && state.Takes(chosen) ? Result<PaymentMethod>.Success(chosen) : SiteOrderErrors.Invalid;
    }

    /// <summary>The boleto goes first: without that nothing takes its place, and what is said of it may be that somebody paid it.</summary>
    private async Task<Result<SiteOrderView>> ReplaceBoletoAsync(
        ChangePaymentMethodCommand command, SiteOrder order, PaymentMethod method, CancellationToken cancellationToken)
    {
        var released = await last.ReleaseAsync(order, CancellationToken.None);
        if (!released.IsSuccess) return released.Error;
        return released.Value.Status == SiteOrderStatus.Pending
            ? await next.MakeAsync(command.Ticket!, released.Value, method, command.Address, cancellationToken)
            : AsItIs(command, released.Value);
    }

    /// <summary>The new charge comes first, and only then the one it replaces is taken back.</summary>
    private async Task<Result<SiteOrderView>> ReplaceAsync(
        ChangePaymentMethodCommand command, SiteOrder order, PaymentMethod method, CancellationToken cancellationToken)
    {
        var made = await next.MakeAsync(command.Ticket!, order, method, command.Address, cancellationToken);
        if (made.IsSuccess && made.Value.Order.Charge?.Id != order.Charge!.Id) await last.TakeBackAsync(order.Charge.Id, CancellationToken.None);
        return made;
    }
}
