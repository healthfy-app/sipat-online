namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>Tells the operation that an order already paid was paid again by another charge: somebody has money to get back.</summary>
public interface IPaidTwiceAlarm
{
    void Raise(SiteOrder order, GatewayPayment second);
}
