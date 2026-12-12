using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// Brings an order up to date with its payment. The notice only says which payment to look at: the state and the value are
/// read from the gateway, so a repeated, late or forged notice changes nothing that is not true there. The answer says
/// whether the payment is one of the site's.
/// </summary>
public sealed class SettlePayment(ISiteOrderStore orders, IPaymentGateway gateway, TimeProvider clock) : IUseCase<SettlePaymentCommand, bool>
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
            await orders.MarkPaidAsync(id, clock.GetUtcNow(), cancellationToken);
        // a first charge given back after the buyer paid by another one does not undo the purchase
        else if (payment.State == PaymentState.Returned && payment.Id == order.Charge?.Id)
            await orders.MarkRefundedAsync(id, cancellationToken);
        return Result<bool>.Success(true);
    }
}
