using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Orders.Charging;

/// <summary>
/// Tells the operation that an order already paid was paid again by another charge, or that one it marked as given back was
/// paid at the bank only now: somebody may have money to get back. The
/// boletos are gone over many times a day, so the same charge may come here again: it is told once.
/// </summary>
public interface IPaidTwiceAlarm
{
    void Raise(SiteOrder order, GatewayPayment second);
}
