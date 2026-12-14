using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>A gateway in memory: it numbers the charges, and a test says what became of each one.</summary>
internal sealed class FakePaymentGateway : IPaymentGateway
{
    /// <summary>How long an order waits for the answer of a card.</summary>
    public static readonly TimeSpan CardHold = TimeSpan.FromMinutes(2);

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

    /// <summary>The terms of a card typed on the site; without them the site takes none.</summary>
    public CardTerms? Card { get; set; }

    /// <summary>What it says of the next card. A silence keeps nothing; a test says later whether the charge came to be.</summary>
    public CardAnswer CardAnswer { get; set; } = CardAnswer.Paid;

    /// <summary>How much a card is charged, when it is not what the order costs.</summary>
    public decimal? CardCharged { get; set; }

    /// <summary>The cards it was sent, by the charge each one was to pay.</summary>
    public List<(string ChargeId, CardPayment Card)> Cards { get; } = [];

    public TimeProvider Clock { get; set; } = TimeProvider.System;

    public Task<PaymentsState> StateAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new PaymentsState(IsOn && Pix, IsOn && Pix, Card, IsOn && Boletos));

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

    public PaymentCharge? NextCardCharge(SiteOrder order) => new($"pay_{made + 1}", null, null, null, Clock.GetUtcNow() + CardHold);

    public Task<CardAnswer> ChargeCardAsync(SiteOrder order, CardPayment card, CancellationToken cancellationToken)
    {
        // as a call over the network: one that is given up is not made
        cancellationToken.ThrowIfCancellationRequested();
        var id = order.Charge!.Id;
        made++;
        Cards.Add((id, card));
        if (Down) return Task.FromResult(CardAnswer.Unknown);
        // a card the bank refused is a charge that ended; one the gateway did not take is no charge at all
        if (CardAnswer.Outcome == CardOutcome.Paid) Keep(id, order, PaymentState.Paid);
        else if (CardAnswer is { Outcome: CardOutcome.Refused, Refusal: not CardRefusal.NotTaken }) Keep(id, order, PaymentState.Ended);
        return Task.FromResult(CardAnswer);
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
        // one already paid is given back, as at PicPay; a boleto is only on its way out, and goes on waiting until the banks know
        if (payments.GetValueOrDefault(chargeId) is { } payment && payment is not { Method: PaymentMethod.Boleto, State: PaymentState.Waiting })
            payments[chargeId] = payment with { State = payment.State == PaymentState.Paid ? PaymentState.Returned : PaymentState.Ended };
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

    /// <summary>A charge the gateway came to have, as a card whose answer was lost on the way.</summary>
    public void Keep(string chargeId, SiteOrder order, PaymentState state) =>
        payments[chargeId] = new GatewayPayment(chargeId, order.Id, CardCharged ?? order.Value, state);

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
