using SipatOnline.Tenancy.Application.Payments;
using SipatOnline.Tenancy.Domain.Payments;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;

/// <summary>The signs in the order they came, by name.</summary>
internal sealed class FakePaymentPulse : IPaymentPulse
{
    public List<string> Signs { get; } = [];

    public PaymentPulse? Kept { get; set; }

    public Task<PaymentPulse?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(Kept);

    public Task NoticedAsync(CancellationToken cancellationToken) => Note("notice");

    public Task AnsweredAsync(CancellationToken cancellationToken) => Note("answer");

    public Task ChargedAsync(CancellationToken cancellationToken) => Note("charge");

    public Task FailedAsync(PaymentFailure failure, CancellationToken cancellationToken) => Note(failure.ToString());

    private Task Note(string sign)
    {
        Signs.Add(sign);
        return Task.CompletedTask;
    }
}
