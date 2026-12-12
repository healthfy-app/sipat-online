using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// Another way to pay the same order, or a new charge in the place of one that can no longer be paid. A charge paid in the
/// meantime settles the order instead; one that still could be paid is taken back once the new one exists, so a gateway that
/// fails halfway never leaves the buyer without a way to pay.
/// </summary>
public sealed class ChangePaymentMethod(ISiteOrderStore orders, ISiteOrderTickets tickets, IPaymentGateway gateway, IUseCase<SettlePaymentCommand, bool> settle,
    TimeProvider clock)
    : IUseCase<ChangePaymentMethodCommand, SiteOrderView>
{
    public async Task<Result<SiteOrderView>> HandleAsync(ChangePaymentMethodCommand command, CancellationToken cancellationToken)
    {
        if (tickets.Read(command.Ticket) is not { } id || await orders.FindAsync(id, cancellationToken) is not { } order)
            return Result<SiteOrderView>.Failure(SiteOrderErrors.NotFound);
        if (!Enum.TryParse<PaymentMethod>(command.Method, true, out var method) || !gateway.Methods.Contains(method))
            return Result<SiteOrderView>.Failure(SiteOrderErrors.Invalid);

        if (order.Charge is { } old)
        {
            var settled = await settle.HandleAsync(new SettlePaymentCommand(old.Id), cancellationToken);
            if (!settled.IsSuccess) return Result<SiteOrderView>.Failure(settled.Error);
            order = await orders.FindAsync(id, cancellationToken) ?? order;
        }

        if (order.Status != SiteOrderStatus.Pending) return Result<SiteOrderView>.Success(new SiteOrderView(command.Ticket!, order));

        var unpaid = order.Charge;
        PaymentCharge charge;
        try
        {
            var ended = unpaid is not null && await HasEndedAsync(unpaid, cancellationToken);
            if (unpaid is not null && !ended && order.Method == method)
                return Result<SiteOrderView>.Success(new SiteOrderView(command.Ticket!, order));
            if (ended) unpaid = null;
            charge = await gateway.ChargeAsync(order with { Method = method }, cancellationToken);
        }
        catch (PaymentGatewayException)
        {
            return Result<SiteOrderView>.Failure(SiteOrderErrors.GatewayDown);
        }

        await orders.SetChargeAsync(id, method, charge, cancellationToken);
        if (unpaid is not null) await CancelAsync(unpaid.Id, cancellationToken);
        return Result<SiteOrderView>.Success(new SiteOrderView(command.Ticket!, order with { Method = method, Charge = charge }));
    }

    /// <summary>
    /// Past its time, even if the gateway still calls it waiting; or unknown to the gateway, as after the operation changed the
    /// account: in both the buyer holds a code that no bank takes.
    /// </summary>
    private async Task<bool> HasEndedAsync(PaymentCharge charge, CancellationToken cancellationToken) =>
        charge.Until <= clock.GetUtcNow() || await gateway.FindAsync(charge.Id, cancellationToken) is null or { State: PaymentState.Ended };

    /// <summary>The old charge is already replaced: one that could not be taken back is still settled if somebody pays it.</summary>
    private async Task CancelAsync(string chargeId, CancellationToken cancellationToken)
    {
        try
        {
            await gateway.CancelAsync(chargeId, cancellationToken);
        }
        catch (PaymentGatewayException)
        {
            // the gateway's client logs it; the buyer already has the new charge
        }
    }
}
