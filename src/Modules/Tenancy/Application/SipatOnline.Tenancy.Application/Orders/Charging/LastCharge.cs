using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Orders.Boletos;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Orders.Charging;

/// <summary>
/// The last charge of an order, for whoever is about to make another: settled first, since it may have been paid in the
/// meantime; then where it stands; and taken back once another is in its place.
/// </summary>
public sealed class LastCharge(ISiteOrderStore orders, IPaymentGateway gateway, ILooseCharges loose, IUseCase<SettlePaymentCommand, bool> settle,
    TimeProvider clock)
{
    /// <summary>
    /// After a boleto that did not come: an order that was paid or charged meanwhile has no use for it, and it may have been
    /// issued all the same.
    /// </summary>
    public async Task ClearIfMovedAsync(SiteOrder order)
    {
        if (await orders.FindAsync(order.Id, CancellationToken.None) is { } now && (now.Status != SiteOrderStatus.Pending || now.Charge?.Id != order.Charge?.Id))
            await loose.TakeBackAsync(now, now.Charge?.Id);
    }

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
        // a Pix or a boleto past its time is over even if the gateway still calls it waiting: the buyer is not offered it any more
        if (order.Method != PaymentMethod.Card && charge.Until <= now) return Result<ChargeStanding>.Success(ChargeStanding.Over);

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
        // the card was typed, and the gateway may charge it at any moment, whatever the clock says
        if (payment is { State: PaymentState.Checking }) return Result<ChargeStanding>.Success(ChargeStanding.Held);
        if (charge.Until <= now) return Result<ChargeStanding>.Success(ChargeStanding.Over);
        // unknown to the gateway, as after the operation changed the account: the buyer holds a code that is nobody's. A boleto
        // does not need the gateway any more: the banks take it until its last day
        return Result<ChargeStanding>.Success(payment is null && charge.Boleto is null ? ChargeStanding.Over : ChargeStanding.Open);
    }

    /// <summary>
    /// The order with the charge the gateway has just made for it, kept even if the buyer has left. An order that moved on
    /// meanwhile, as one whose last Pix was paid, stays as it is: the new charge is taken back, so that nobody pays twice.
    /// The one the order has by then may be a boleto that reached it late, and was deleted to make this charge: it is settled,
    /// so the buyer's page does not go on offering a line that no bank takes. The order comes back as it was kept, since more
    /// than the charge may have changed: a boleto puts its company at the door.
    /// </summary>
    public async Task<SiteOrder> KeepAsync(SiteOrder order, PaymentMethod method, PaymentCharge charge)
    {
        var whatever = CancellationToken.None;
        var isKept = await orders.SetChargeAsync(order.Id, order.Charge?.Id, method, charge, whatever);
        var now = await orders.FindAsync(order.Id, whatever) ?? order;
        if (isKept || now.Charge?.Id == charge.Id) return now;
        await TakeBackAsync(charge.Id, whatever);
        return await SettleAsync(now, whatever) is { IsSuccess: true } settled ? settled.Value : now;
    }

    /// <summary>
    /// Takes back the boleto the buyer could still pay, before another charge is made, and settles the order by what the
    /// gateway then says of it: paid or given back in the meantime, the order comes back so. Still waiting, and the buyer could
    /// pay twice: that is refused. One that was taken back is over, and the order says so at once: if what comes next fails, the
    /// buyer's page does not offer it any more.
    /// </summary>
    public async Task<Result<SiteOrder>> ReleaseAsync(SiteOrder order, CancellationToken cancellationToken)
    {
        var charge = order.Charge!;
        var isTaken = await TakeBackAsync(charge.Id, cancellationToken);
        var over = charge with { Until = clock.GetUtcNow() };
        if (isTaken) await orders.SetChargeAsync(order.Id, charge.Id, order.Method, over, cancellationToken);
        var settled = await SettleAsync(order, cancellationToken);
        if (!settled.IsSuccess || settled.Value.Status != SiteOrderStatus.Pending) return settled;
        if (isTaken) return Result<SiteOrder>.Success(settled.Value with { Charge = over });

        var standing = await StandingAsync(order, cancellationToken);
        if (!standing.IsSuccess) return Result<SiteOrder>.Failure(standing.Error);
        return standing.Value == ChargeStanding.Over ? settled : Result<SiteOrder>.Failure(await HeldByAsync(charge.Id, cancellationToken));
    }

    /// <summary>Why a boleto could not be taken back: the gateway did not do it now, or does not know the boleto any more.</summary>
    private async Task<DomainError> HeldByAsync(string chargeId, CancellationToken cancellationToken)
    {
        try
        {
            return await gateway.FindAsync(chargeId, cancellationToken) is null ? BoletoErrors.OutOfReach : BoletoErrors.StillOpen;
        }
        catch (PaymentGatewayException)
        {
            return BoletoErrors.StillOpen;
        }
    }

    /// <summary>Takes back a charge that another one replaces; false when the gateway did not. One that could not be taken back is still settled if somebody pays it.</summary>
    public async Task<bool> TakeBackAsync(string chargeId, CancellationToken cancellationToken)
    {
        try
        {
            await gateway.CancelAsync(chargeId, cancellationToken);
            return true;
        }
        catch (PaymentGatewayException)
        {
            // the gateway's client logs it; the buyer already has the charge that took its place
            return false;
        }
    }
}
