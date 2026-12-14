using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>The signs of the account of the boletos, in the order they came, by name.</summary>
internal sealed class FakeBoletoPulse : IBoletoPulse
{
    private readonly FakePaymentPulse pulse = new();

    public List<string> Signs => pulse.Signs;

    public PaymentPulse? Kept { get => pulse.Kept; set => pulse.Kept = value; }

    public Task<PaymentPulse?> ReadAsync(CancellationToken cancellationToken) => pulse.ReadAsync(cancellationToken);

    public Task NoticedAsync(CancellationToken cancellationToken) => pulse.NoticedAsync(cancellationToken);

    public Task AnsweredAsync(CancellationToken cancellationToken) => pulse.AnsweredAsync(cancellationToken);

    public Task ChargedAsync(CancellationToken cancellationToken) => pulse.ChargedAsync(cancellationToken);

    public Task FailedAsync(PaymentFailure failure, CancellationToken cancellationToken) => pulse.FailedAsync(failure, cancellationToken);
}
