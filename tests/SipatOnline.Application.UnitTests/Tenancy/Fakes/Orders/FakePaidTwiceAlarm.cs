using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;

internal sealed class FakePaidTwiceAlarm : IPaidTwiceAlarm
{
    public List<string> Raised { get; } = [];

    public void Raise(SiteOrder order, GatewayPayment second) => Raised.Add(second.Id);
}
