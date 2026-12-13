using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// Brings an order up to date with its payment. The notice only says which payment to look at: the state and the value are
/// read from the gateway, so a repeated, late or forged notice changes nothing that is not true there. The answer says
/// whether the payment is one of the site's. The e-mails of a paid order are asked with the step itself, in one transaction:
/// only the call that took the order to paid asks for them, so a notice that comes twice sends them once.
/// </summary>
public sealed class SettlePayment(ISiteOrderStore orders, IPaymentGateway gateway, ISiteMailOutbox mails, IApplicationUnitOfWork unitOfWork,
    IPaidTwiceAlarm alarm, TimeProvider clock)
    : IUseCase<SettlePaymentCommand, bool>
{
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
            if (order.Status == SiteOrderStatus.Pending) return await PayAsync(order, payment, cancellationToken) ? true : null;
            if (payment.Id != order.Charge?.Id) alarm.Raise(order, payment);
            return true;
        }

        // a first charge given back after the buyer paid by another one does not undo the purchase; and an order that was
        // never paid has nothing to undo, as with a card the bank took and gave back by itself: it goes on waiting
        if (payment.State == PaymentState.Returned && payment.Id == order.Charge?.Id && order.Status != SiteOrderStatus.Pending)
            await orders.MarkRefundedAsync(id, cancellationToken);
        return true;
    }

    private async Task<bool> PayAsync(SiteOrder order, GatewayPayment payment, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var isPaid = await orders.MarkPaidAsync(order.Id, order.Charge?.Id, payment, clock.GetUtcNow(), cancellationToken);
        if (isPaid)
        {
            await mails.AddAsync(SiteMailKind.OrderPaid, order.Id, TimeSpan.Zero, cancellationToken);
            await mails.AddAsync(SiteMailKind.OrderSold, order.Id, TimeSpan.Zero, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return isPaid;
    }
}
