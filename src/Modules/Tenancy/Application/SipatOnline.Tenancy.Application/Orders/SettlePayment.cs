using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// Brings an order up to date with its payment. The notice only says which payment to look at: the state and the value are
/// read from the gateway, so a repeated, late or forged notice changes nothing that is not true there. The answer says
/// whether the payment is one of the site's. What follows from a paid order goes with the step itself, in one transaction:
/// only the call that took the order to paid brings it about, so a notice that comes twice does it once.
/// </summary>
public sealed class SettlePayment(ISiteOrderStore orders, IPaymentGateway gateway, PaidOrder paid, IApplicationUnitOfWork unitOfWork,
    IPaidTwiceAlarm alarm, TimeProvider clock)
    : IUseCase<SettlePaymentCommand, bool>
{
    /// <summary>Who the company's history says let it in: nobody of the operation did, the payment came.</summary>
    private const string Actor = "site";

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
        if (payment.State == PaymentState.Paid && payment.Id != order.Charge?.Id &&
            await gateway.FindAsync(chargeId, cancellationToken) is { } now)
        {
            payment = now;
        }

        if (payment.State == PaymentState.Paid && payment.Value >= order.Value)
        {
            // one the operation marked by hand is settled too: from here on it is the gateway that says it was paid
            if (order.Status == SiteOrderStatus.Pending || order is { PaidByHand: true, Payment: OrderPaymentStatus.Paid })
                return await PayAsync(order, payment, cancellationToken) ? true : null;
            // and so is one the operation marked as paid and as given back: the bank only paid it now
            if (payment.Id != order.Charge?.Id || order is { PaidByHand: true, Payment: OrderPaymentStatus.Refunded }) alarm.Raise(order, payment);
            return true;
        }

        // a first charge given back after the buyer paid by another one does not undo the purchase; and an order that was
        // never paid has nothing to undo, as with a card the bank took and gave back by itself: it goes on waiting
        if (payment.State == PaymentState.Returned && payment.Id == order.Charge?.Id && order.Status != SiteOrderStatus.Pending)
            await orders.MarkRefundedAsync(id, cancellationToken);
        if (payment.State == PaymentState.Ended) await EndAsync(order, payment.Id, cancellationToken);
        return true;
    }

    /// <summary>
    /// A boleto that will never be paid, as one the banks did not register: it says it is valid for weeks, and the buyer's page
    /// must offer another now. A Pix ends by its own time, within the hour.
    /// </summary>
    private async Task EndAsync(SiteOrder order, string chargeId, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        if (order is { Status: SiteOrderStatus.Pending, Charge: { Boleto: not null } charge } && charge.Id == chargeId && !(charge.Until <= now))
            await orders.SetChargeAsync(order.Id, charge.Id, order.Method, charge with { Until = now }, cancellationToken);
    }

    private async Task<bool> PayAsync(SiteOrder order, GatewayPayment payment, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var isPaid = await orders.MarkPaidAsync(order.Id, order.Charge?.Id, payment, clock.GetUtcNow(), cancellationToken);
        if (isPaid) await paid.FollowAsync(order.Id, Actor, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        if (isPaid && order.Charge is { Boleto: not null } left && left.Id != payment.Id) await CloseAsync(left.Id, cancellationToken);
        return isPaid;
    }

    /// <summary>
    /// Takes back the boleto the buyer was holding when an older charge paid the order: it could be paid for weeks still. When
    /// the gateway does not take it back, whoever pays it makes the alarm ring.
    /// </summary>
    private async Task CloseAsync(string chargeId, CancellationToken cancellationToken)
    {
        try
        {
            await gateway.CancelAsync(chargeId, cancellationToken);
        }
        catch (PaymentGatewayException)
        {
            // the gateway's client logs it
        }
    }
}
