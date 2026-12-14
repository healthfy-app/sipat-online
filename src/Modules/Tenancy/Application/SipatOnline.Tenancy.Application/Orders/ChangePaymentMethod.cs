using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// Another way to pay the same order, or a new charge in the place of one that can no longer be paid. A charge paid in the
/// meantime settles the order instead. A Pix that still could be paid is taken back once the new charge exists, so a gateway
/// that fails halfway does not leave the buyer without a way to pay: forgotten, it ends within the hour. A boleto is paid for
/// weeks, by whoever it was sent to: it is taken back first, and without that nothing takes its place. While a card that was
/// sent may yet be charged, nothing else is.
/// </summary>
public sealed class ChangePaymentMethod(ISiteOrderStore orders, ISiteOrderTickets tickets, IPaymentGateway gateway, LastCharge last, NextCharge next)
    : IUseCase<ChangePaymentMethodCommand, SiteOrderView>
{
    public async Task<Result<SiteOrderView>> HandleAsync(ChangePaymentMethodCommand command, CancellationToken cancellationToken)
    {
        if (tickets.Read(command.Ticket) is not { } id || await orders.FindAsync(id, cancellationToken) is not { } found)
            return Result<SiteOrderView>.Failure(SiteOrderErrors.NotFound);
        var state = await gateway.StateAsync(cancellationToken);
        if (!state.On) return Result<SiteOrderView>.Failure(SiteOrderErrors.PaymentsOff);
        // a card is not asked for here: the page sends it once it is typed
        if (!Enum.TryParse<PaymentMethod>(command.Method, true, out var method) || method == PaymentMethod.Card || !state.Takes(method))
            return Result<SiteOrderView>.Failure(SiteOrderErrors.Invalid);

        var settled = await last.SettleAsync(found, cancellationToken);
        if (!settled.IsSuccess) return Result<SiteOrderView>.Failure(settled.Error);
        var order = settled.Value;
        if (order.Status != SiteOrderStatus.Pending) return Result<SiteOrderView>.Success(new SiteOrderView(command.Ticket!, order));

        var standing = await last.StandingAsync(order, cancellationToken);
        if (!standing.IsSuccess) return Result<SiteOrderView>.Failure(standing.Error);
        if (standing.Value == ChargeStanding.Held) return Result<SiteOrderView>.Success(new SiteOrderView(command.Ticket!, order, Confirming: true));
        if (standing.Value == ChargeStanding.Open && order.Method == method)
            return Result<SiteOrderView>.Success(new SiteOrderView(command.Ticket!, order));

        var isOpen = standing.Value == ChargeStanding.Open;
        if (isOpen && order.Charge is { Boleto: not null })
        {
            var released = await last.ReleaseAsync(order, CancellationToken.None);
            if (!released.IsSuccess) return Result<SiteOrderView>.Failure(released.Error);
            (order, isOpen) = (released.Value, false);
            if (order.Status != SiteOrderStatus.Pending) return Result<SiteOrderView>.Success(new SiteOrderView(command.Ticket!, order));
        }

        var made = await next.MakeAsync(command.Ticket!, order, method, command.Address, cancellationToken);
        if (made.IsSuccess && isOpen && made.Value.Order.Charge?.Id != order.Charge!.Id)
            await last.TakeBackAsync(order.Charge.Id, CancellationToken.None);
        return made;
    }
}
