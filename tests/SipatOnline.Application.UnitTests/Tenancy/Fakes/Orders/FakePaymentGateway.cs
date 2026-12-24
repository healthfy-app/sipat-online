using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Domain.Orders;
using SipatOnline.Tenancy.Domain.Payments;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;

/// <summary>A gateway in memory: it numbers the charges, and a test says what became of each one.</summary>
internal sealed class FakePaymentGateway : IPaymentGateway
{
    private readonly Dictionary<string, GatewayPayment> payments = [];
    private int made;

    public bool IsOn { get; set; } = true;

    /// <summary>Whether it issues boletos, which a site may have without the Pix or the other way round.</summary>
    public bool Boletos { get; set; } = true;

    public bool Pix { get; set; } = true;

    /// <summary>The line and the day of every boleto it issues.</summary>
    public static readonly BoletoSlip Slip = new("38090100060000112208433949490990511690000003199", new DateOnly(2026, 12, 14));

    /// <summary>Whether it lets an account in.</summary>
    public bool Accepts { get; set; } = true;

    /// <summary>Whether it takes cards, on a page of its own.</summary>
    public bool Card { get; set; }

    public TimeProvider Clock { get; set; } = TimeProvider.System;

    public Task<PaymentsState> StateAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new PaymentsState(IsOn && Pix, IsOn && Pix, IsOn && Card, IsOn && Boletos));

    /// <summary>While true, no call is answered.</summary>
    public bool Down { get; set; }

    /// <summary>While false, no new charge is made; the ones there are still answer.</summary>
    public bool Charges { get; set; } = true;

    public List<string> Cancelled { get; } = [];

    /// <summary>Whether it takes back a charge when asked; when not, the charge goes on as it was.</summary>
    public bool TakesBack { get; set; } = true;

    /// <summary>What happens right after a charge is taken back.</summary>
    public Action? AfterCancel { get; set; }

    public IReadOnlyCollection<GatewayPayment> Payments => payments.Values;

    public Task<PaymentCharge> ChargeAsync(SiteOrder order, CancellationToken cancellationToken)
    {
        Answer();
        if (!Charges) throw new PaymentGatewayException("not now");
        var id = $"pay_{++made}";
        payments[id] = new GatewayPayment(id, order.Id, order.Value, PaymentState.Waiting, order.Method);
        return Task.FromResult(order.Method == PaymentMethod.Boleto
            ? new PaymentCharge(id, null, null, null, Clock.GetUtcNow().AddDays(35), Slip)
            : new PaymentCharge(id, "pagina", null, "codigo"));
    }

    public Task<GatewayPayment?> FindAsync(string chargeId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Answer();
        return Task.FromResult(payments.GetValueOrDefault(chargeId));
    }

    public Task CancelAsync(string chargeId, CancellationToken cancellationToken)
    {
        Answer();
        if (!TakesBack) throw new PaymentGatewayException("not now");
        Cancelled.Add(chargeId);
        if (payments.GetValueOrDefault(chargeId) is { } payment) payments[chargeId] = payment with { State = PaymentState.Ended };
        AfterCancel?.Invoke();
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
