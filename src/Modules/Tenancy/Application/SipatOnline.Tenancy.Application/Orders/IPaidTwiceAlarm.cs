namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// Tells the operation that an order already paid was paid again by another charge: somebody has money to get back. The
/// boletos are gone over many times a day, so the same charge may come here again: it is told once.
/// </summary>
public interface IPaidTwiceAlarm
{
    void Raise(SiteOrder order, GatewayPayment second);
}
