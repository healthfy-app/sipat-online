using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>A gateway in memory: it numbers the charges, and a test says what became of each one.</summary>
internal sealed class FakePaymentGateway : IPaymentGateway
{
    private readonly Dictionary<string, GatewayPayment> payments = [];
    private int made;

    public bool IsOn { get; set; } = true;

    public IReadOnlyList<PaymentMethod> Methods => Enum.GetValues<PaymentMethod>();

    /// <summary>Whether it lets an account in.</summary>
    public bool Accepts { get; set; } = true;

    public Task<PaymentsState> StateAsync(CancellationToken cancellationToken) => Task.FromResult(new PaymentsState(IsOn, IsOn));

    /// <summary>While true, no call is answered.</summary>
    public bool Down { get; set; }

    public List<string> Cancelled { get; } = [];

    public IReadOnlyCollection<GatewayPayment> Payments => payments.Values;

    public Task<PaymentCharge> ChargeAsync(SiteOrder order, CancellationToken cancellationToken)
    {
        Answer();
        var id = $"pay_{++made}";
        payments[id] = new GatewayPayment(id, order.Id, order.Value, PaymentState.Waiting);
        return Task.FromResult(new PaymentCharge(id, "pagina", null, order.Method == PaymentMethod.Pix ? "codigo" : null));
    }

    public Task<GatewayPayment?> FindAsync(string chargeId, CancellationToken cancellationToken)
    {
        Answer();
        return Task.FromResult(payments.GetValueOrDefault(chargeId));
    }

    public Task CancelAsync(string chargeId, CancellationToken cancellationToken)
    {
        Answer();
        Cancelled.Add(chargeId);
        return Task.CompletedTask;
    }

    public Task<bool> IsAuthenticAsync(string? token, CancellationToken cancellationToken) => Task.FromResult(true);

    public Task<bool> AcceptsAsync(PaymentAccount account, CancellationToken cancellationToken)
    {
        Answer();
        return Task.FromResult(Accepts);
    }

    /// <summary>Another account took the place of this one: the charge is not known any more.</summary>
    public void Forget(string chargeId) => payments.Remove(chargeId);

    public void Set(string chargeId, PaymentState state, decimal? value = null, Guid? orderId = null)
    {
        var payment = payments[chargeId];
        payments[chargeId] = payment with { State = state, Value = value ?? payment.Value, OrderId = orderId ?? payment.OrderId };
    }

    private void Answer()
    {
        if (Down) throw new PaymentGatewayException("down");
    }
}
