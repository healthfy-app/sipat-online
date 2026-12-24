using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Orders.Charging;

/// <summary>
/// Brings an order up to date with its payment. The notice only says which payment to look at: the state and the value are
/// read from the gateway, so a repeated, late or forged notice changes nothing that is not true there. The answer says
/// whether the payment is one of the site's. What follows from a paid order goes with the step itself, in one transaction:
/// only the call that took the order to paid brings it about, so a notice that comes twice does it once.
/// </summary>
public sealed class SettlePayment(ISiteOrderStore orders, IPaymentGateway gateway, PaidOrder paid, IApplicationUnitOfWork unitOfWork,
    LeftCharges left, TimeProvider clock)
    : IUseCase<SettlePaymentCommand, bool>
{
    /// <summary>Who the company's history says let it in: nobody of the operation did, the payment came.</summary>
    private const string Actor = AuditActors.Site;

    /// <summary>How many times the payment is read again because the order changed its charge meanwhile.</summary>
    private const int Tries = 3;

    public async Task<Result<bool>> HandleAsync(SettlePaymentCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.ChargeId)) return Result<bool>.Success(false);
        try
        {
            for (var tried = 0; tried < Tries; tried++)
            {
                if (await SettleAsync(command.ChargeId, cancellationToken) is { } isOurs) return Result<bool>.Success(isOurs);
            }
        }
        catch (PaymentGatewayException)
        {
            return Result<bool>.Failure(SiteOrderErrors.GatewayDown);
        }

        return Result<bool>.Success(true);
    }

    /// <summary>Whether the payment is one of the site's, now settled; null when the order changed its charge between the reading and the step.</summary>
    private async Task<bool?> SettleAsync(string chargeId, CancellationToken cancellationToken)
    {
        // the account may charge for other things too: those are not the site's to settle
        if (await gateway.FindAsync(chargeId, cancellationToken) is not { OrderId: { } id } payment ||
            await orders.FindAsync(id, cancellationToken) is not { } order)
        {
            return false;
        }

        // a charge that another one replaced was given back before that: what was read may be from before, so it is read again
        if (payment.State == PaymentState.Paid && payment.Id != order.Charge?.Id) payment = await gateway.FindAsync(chargeId, cancellationToken) ?? payment;

        if (payment.State == PaymentState.Paid && payment.Value >= order.Value) return await PaidAsync(order, payment, cancellationToken);
        if (payment.State == PaymentState.Returned) await ReturnedAsync(order, payment, cancellationToken);
        if (payment.State is PaymentState.Ended or PaymentState.Returned) await EndAsync(order, payment.Id, cancellationToken);
        return true;
    }

    /// <summary>The whole value came: the order goes to paid, or the operation hears of money it did not wait for. Null as in <see cref="SettleAsync"/>.</summary>
    private async Task<bool?> PaidAsync(SiteOrder order, GatewayPayment payment, CancellationToken cancellationToken)
    {
        // one the operation marked by hand is settled too: from here on it is the gateway that says it was paid
        if (order.Status == SiteOrderStatus.Pending || order is { PaidByHand: true, Payment: OrderPaymentStatus.Paid })
            return await PayAsync(order, payment, cancellationToken) ? true : null;
        // and so is one the operation marked as paid and as given back: the bank only paid it now
        left.Tell(order, payment);
        return true;
    }

    /// <summary>
    /// A first charge given back after the buyer paid by another one does not undo the purchase; and an order that was never
    /// paid has nothing to undo, as with a card the bank took and gave back by itself: it goes on waiting, for another charge.
    /// One the operation marked as paid was paid some other way: it goes on paid, and the operation hears of the charge.
    /// </summary>
    private async Task ReturnedAsync(SiteOrder order, GatewayPayment payment, CancellationToken cancellationToken)
    {
        if (payment.Id != order.Charge?.Id || order.Status == SiteOrderStatus.Pending) return;
        if (order is { PaidByHand: true, Payment: OrderPaymentStatus.Paid }) left.TellGivenBack(order, payment);
        else await RefundAsync(order, cancellationToken);
    }

    /// <summary>
    /// A charge that will never be paid, as one that somebody deleted at the gateway or gave back: it says it is valid for days or weeks, and
    /// the buyer's page must offer another now.
    /// </summary>
    private async Task EndAsync(SiteOrder order, string chargeId, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        if (order is { Status: SiteOrderStatus.Pending, Charge: { } charge } && charge.Id == chargeId && !(charge.Until <= now))
            await orders.SetChargeAsync(order.Id, charge.Id, order.Method, charge with { Until = now }, cancellationToken);
    }

    /// <summary>The purchase is undone. A renewal also takes its company back to what it had, in the same transaction as the mark.</summary>
    private async Task RefundAsync(SiteOrder order, CancellationToken cancellationToken)
    {
        if (!order.IsRenewal)
        {
            await orders.MarkRefundedAsync(order.Id, cancellationToken);
            return;
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        await orders.MarkRefundedAsync(order.Id, cancellationToken);
        await paid.GivenBackAsync(order, Actor, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<bool> PayAsync(SiteOrder order, GatewayPayment payment, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var isPaid = await orders.MarkPaidAsync(order.Id, order.Charge?.Id, payment, clock.GetUtcNow(), cancellationToken);
        if (isPaid) await paid.FollowAsync(order.Id, Actor, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        if (isPaid) await left.CloseAsync(order, payment);
        return isPaid;
    }
}
