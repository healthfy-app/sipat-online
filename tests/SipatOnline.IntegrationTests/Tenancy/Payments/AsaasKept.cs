using SipatOnline.Tenancy.Application.Payments;
using SipatOnline.Tenancy.Domain.Payments;

namespace SipatOnline.IntegrationTests.Tenancy.Payments;

/// <summary>The account and its signs, in memory, for the tests that talk to Asaas without a database.</summary>
internal sealed class AsaasKept(PaymentAccount? kept) : IPaymentAccountStore, IPaymentPulse
{
    public PaymentAccount? Kept { get; set; } = kept;

    public List<string> Signs { get; } = [];

    public bool CanKeep => true;

    public Task<PaymentAccount?> FindAsync(CancellationToken cancellationToken) => Task.FromResult(Kept);

    public Task SaveAsync(PaymentAccount account, CancellationToken cancellationToken) => Keep(account);

    public Task SetWaysAsync(PaymentWays ways, CancellationToken cancellationToken) => Keep(Kept! with { Ways = ways });

    public Task RemoveAsync(CancellationToken cancellationToken) => Keep(null);

    public Task<PaymentPulse?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult<PaymentPulse?>(null);

    public Task NoticedAsync(CancellationToken cancellationToken) => Note("noticed");

    public Task AnsweredAsync(CancellationToken cancellationToken) => Note("answered");

    public Task ChargedAsync(CancellationToken cancellationToken) => Note("charged");

    public Task FailedAsync(PaymentFailure failure, CancellationToken cancellationToken) => Note(failure.ToString());

    private Task Keep(PaymentAccount? account)
    {
        Kept = account;
        return Task.CompletedTask;
    }

    private Task Note(string sign)
    {
        Signs.Add(sign);
        return Task.CompletedTask;
    }
}
