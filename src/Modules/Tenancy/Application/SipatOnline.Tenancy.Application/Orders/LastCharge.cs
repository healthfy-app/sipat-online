using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// The last charge of an order, for whoever is about to make another: settled first, since it may have been paid in the
/// meantime; then where it stands; and taken back once another is in its place.
/// </summary>
public sealed class LastCharge(ISiteOrderStore orders, IPaymentGateway gateway, ILooseBoletos loose, IUseCase<SettlePaymentCommand, bool> settle,
    TimeProvider clock)
{
    /// <summary>Whether the next boleto of the order was already asked for, and did not reach it.</summary>
    public bool IsAsked(SiteOrder order) => loose.IsAsked(order);

    /// <summary>Takes back the boletos that never reached the order, before it is charged in another way; false while one may still be paid.</summary>
    public Task<bool> ClearAsync(SiteOrder order) => loose.TakeBackAsync(order);

    /// <summary>The same, after a boleto that did not come: an order that was paid or charged meanwhile has no use for it.</summary>
    public async Task ClearIfMovedAsync(SiteOrder order)
    {
        if (await orders.FindAsync(order.Id, CancellationToken.None) is { } now && (now.Status != SiteOrderStatus.Pending || now.Charge?.Id != order.Charge?.Id))
            await ClearAsync(order);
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
        // (a Pix under a card's id is one whose answer was lost before the order kept it: nobody has its code, and it is taken back as any other)
        if (order.HasTypedCard && payment is not { IsPix: true }) return Result<ChargeStanding>.Success(payment is not null || charge.Until > now ? ChargeStanding.Held : ChargeStanding.Over);
        // unknown to the gateway, as after the operation changed the account: the buyer holds a code that is nobody's. A boleto
        // does not need the gateway any more: the banks take it until its last day
        return Result<ChargeStanding>.Success(payment is null && charge.Boleto is null ? ChargeStanding.Over : ChargeStanding.Open);
    }

    /// <summary>
    /// The order with the charge the gateway has just made for it, kept even if the buyer has left. An order that moved on
    /// meanwhile, as one whose last Pix was paid, stays as it is: the new charge is taken back, so that nobody pays twice.
    /// It comes back as it was kept, since more than the charge may have changed: a boleto puts its company at the door.
    /// </summary>
    public async Task<SiteOrder> KeepAsync(SiteOrder order, PaymentMethod method, PaymentCharge charge)
    {
        var whatever = CancellationToken.None;
        var isKept = await orders.SetChargeAsync(order.Id, order.Charge?.Id, method, charge, whatever);
        var now = await orders.FindAsync(order.Id, whatever) ?? order;
        if (!isKept && now.Charge?.Id != charge.Id) await TakeBackAsync(charge.Id, whatever);
        return now;
    }

    /// <summary>
    /// Takes back the charge the buyer could still pay, before another is made, and settles the order by what the gateway then
    /// says of it: paid or given back in the meantime, the order comes back so. Still waiting, and the buyer could pay twice:
    /// that is refused. A boleto whose end the gateway took on is over, though it goes on listed until the banks know it; the
    /// order says so at once, and if what comes next fails the buyer's page does not offer it any more.
    /// </summary>
    public async Task<Result<SiteOrder>> ReleaseAsync(SiteOrder order, CancellationToken cancellationToken)
    {
        var charge = order.Charge!;
        var isBoleto = charge.Boleto is not null;
        var isTaken = await TakeBackAsync(charge.Id, cancellationToken);
        var over = charge with { Until = clock.GetUtcNow() };
        if (isBoleto && isTaken) await orders.SetChargeAsync(order.Id, charge.Id, order.Method, over, cancellationToken);
        var settled = await SettleAsync(order, cancellationToken);
        if (!settled.IsSuccess || settled.Value.Status != SiteOrderStatus.Pending) return settled;
        if (isBoleto && isTaken) return Result<SiteOrder>.Success(settled.Value with { Charge = over });

        var standing = await StandingAsync(order, cancellationToken);
        if (!standing.IsSuccess) return Result<SiteOrder>.Failure(standing.Error);
        if (standing.Value == ChargeStanding.Over) return settled;
        return Result<SiteOrder>.Failure(isBoleto ? await HeldByAsync(charge.Id, cancellationToken) : CardErrors.PixOpen);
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

    /// <summary>Whether the order waits for the answer of a card, by the clock alone: the buyer's page asks it every few seconds.</summary>
    public bool AwaitsCard(SiteOrder order) =>
        order is { Status: SiteOrderStatus.Pending, HasTypedCard: true, Charge.Until: { } until } && until > clock.GetUtcNow();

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
