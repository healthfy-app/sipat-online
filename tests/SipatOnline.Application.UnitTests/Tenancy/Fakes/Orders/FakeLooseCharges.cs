using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;

/// <summary>Takes back every charge of an order but one, through the gateway of the same test.</summary>
internal sealed class FakeLooseCharges(FakePaymentGateway gateway) : ILooseCharges
{
    /// <summary>The orders gone over, and the charge each one was left with.</summary>
    public List<(Guid Order, string? But)> Cleared { get; } = [];

    public async Task TakeBackAsync(SiteOrder order, string? but)
    {
        Cleared.Add((order.Id, but));
        foreach (var payment in gateway.Payments.Where(payment => payment.OrderId == order.Id && payment.State == PaymentState.Waiting && payment.Id != but).ToList())
        {
            try
            {
                await gateway.CancelAsync(payment.Id, CancellationToken.None);
            }
            catch (PaymentGatewayException)
            {
                // as the real one, it does not throw
            }
        }
    }
}
