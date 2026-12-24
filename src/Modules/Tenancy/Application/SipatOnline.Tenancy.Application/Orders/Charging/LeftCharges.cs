using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Orders.Charging;

/// <summary>
/// The charges that no longer count for an order that has just been paid, or was paid before: what could still be paid is taken
/// back, and money that came or went where the order did not wait for it is told.
/// </summary>
public sealed class LeftCharges(ILooseCharges loose, IPaymentAlarm alarm)
{
    /// <summary>
    /// Takes back the charges of an order that another one paid, which could still be paid, a boleto for weeks: the one the
    /// buyer was holding, and the ones that never reached the order. When the gateway does not take one back, whoever pays it
    /// makes the alarm ring.
    /// </summary>
    public Task CloseAsync(SiteOrder order, GatewayPayment payment) => loose.TakeBackAsync(order, payment.Id);

    /// <summary>Tells the operation of a payment that came to an order already settled by another, or that it marked by hand as given back.</summary>
    public void Tell(SiteOrder order, GatewayPayment payment)
    {
        if (payment.Id != order.Charge?.Id || order is { PaidByHand: true, Payment: OrderPaymentStatus.Refunded }) alarm.Raise(order, payment);
    }

    /// <summary>Tells the operation that the bank gave back the charge of an order it marked by hand as paid, which goes on paid.</summary>
    public void TellGivenBack(SiteOrder order, GatewayPayment payment) => alarm.Raise(order, payment);
}
