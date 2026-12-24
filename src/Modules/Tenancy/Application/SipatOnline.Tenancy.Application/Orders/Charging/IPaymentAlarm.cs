using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Orders.Charging;

/// <summary>
/// Tells the operation of a payment that does not fit its order, for it to look where the money is: an order already paid was
/// paid again by another charge, one it marked as given back was paid at the bank only now, or the bank gave back the charge
/// of one it marked as paid. The charges are gone over many times a day, so the same news may come here again: it is told once.
/// </summary>
public interface IPaymentAlarm
{
    void Raise(SiteOrder order, GatewayPayment payment);
}
