using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;

internal sealed class FakePaymentAlarm : IPaymentAlarm
{
    public List<string> Raised { get; } = [];

    public void Raise(SiteOrder order, GatewayPayment payment) => Raised.Add(payment.Id);
}
