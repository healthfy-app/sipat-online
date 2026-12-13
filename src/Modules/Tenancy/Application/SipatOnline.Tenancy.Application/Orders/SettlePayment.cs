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
public sealed class SettlePayment(ISiteOrderStore orders, IPaymentGateway gateway, ISiteMailOutbox mails, IApplicationUnitOfWork unitOfWork, TimeProvider clock)
    : IUseCase<SettlePaymentCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(SettlePaymentCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.ChargeId)) return Result<bool>.Success(false);
        GatewayPayment? payment;
        try
        {
            payment = await gateway.FindAsync(command.ChargeId, cancellationToken);
        }
        catch (PaymentGatewayException)
        {
            return Result<bool>.Failure(SiteOrderErrors.GatewayDown);
        }

        // the account may charge for other things too: those are not the site's to settle
        if (payment?.OrderId is not { } id || await orders.FindAsync(id, cancellationToken) is not { } order)
            return Result<bool>.Success(false);

        if (payment.State == PaymentState.Paid && payment.Value >= order.Value)
            await PayAsync(id, cancellationToken);
        // a first charge given back after the buyer paid by another one does not undo the purchase; and an order that was
        // never paid has nothing to undo, as with a card the bank took and gave back by itself: it goes on waiting
        else if (payment.State == PaymentState.Returned && payment.Id == order.Charge?.Id && order.Status != SiteOrderStatus.Pending)
            await orders.MarkRefundedAsync(id, cancellationToken);
        return Result<bool>.Success(true);
    }

    private async Task PayAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (await orders.MarkPaidAsync(id, clock.GetUtcNow(), cancellationToken))
        {
            await mails.AddAsync(SiteMailKind.OrderPaid, id, TimeSpan.Zero, cancellationToken);
            await mails.AddAsync(SiteMailKind.OrderSold, id, TimeSpan.Zero, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }
}
