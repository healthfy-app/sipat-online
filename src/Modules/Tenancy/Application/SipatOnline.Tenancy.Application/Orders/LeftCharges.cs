namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>The other charges of an order that has just been paid, or was paid before: what could still be paid is taken back, and what was paid twice is told.</summary>
public sealed class LeftCharges(IPaymentGateway gateway, ILooseBoletos loose, IPaidTwiceAlarm alarm)
{
    /// <summary>
    /// Takes back the boletos of an order that another charge paid, which could be paid for weeks still: the one the buyer
    /// was holding, and the ones that never reached the order. When the gateway does not take one back, whoever pays it makes
    /// the alarm ring.
    /// </summary>
    public async Task CloseAsync(SiteOrder order, GatewayPayment payment, CancellationToken cancellationToken)
    {
        if (order.Charge is { Boleto: not null } left && left.Id != payment.Id)
        {
            try
            {
                await gateway.CancelAsync(left.Id, cancellationToken);
            }
            catch (PaymentGatewayException)
            {
                // the gateway's client logs it
            }
        }

        await loose.TakeBackAsync(order, payment.Id);
    }

    /// <summary>Tells the operation of a payment that came to an order already settled by another, or that it marked by hand as given back.</summary>
    public void Tell(SiteOrder order, GatewayPayment payment)
    {
        if (payment.Id != order.Charge?.Id || order is { PaidByHand: true, Payment: OrderPaymentStatus.Refunded }) alarm.Raise(order, payment);
    }
}
