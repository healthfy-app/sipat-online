using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

internal sealed class FakePaidTwiceAlarm : IPaidTwiceAlarm
{
    public List<string> Raised { get; } = [];

    public void Raise(SiteOrder order, GatewayPayment second) => Raised.Add(second.Id);
}
