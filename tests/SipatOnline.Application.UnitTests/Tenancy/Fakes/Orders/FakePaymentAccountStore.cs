using SipatOnline.Tenancy.Application.Payments;
using SipatOnline.Tenancy.Domain.Payments;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;

/// <summary>The account in memory; a save, a removal and a change of the ways to pay are noted in the journal shared with the audit.</summary>
internal sealed class FakePaymentAccountStore(List<string> journal) : IPaymentAccountStore
{
    public bool CanKeep { get; set; } = true;

    public PaymentAccount? Kept { get; set; }

    /// <summary>What happens right after an account is kept or forgotten, as the operation closing the page.</summary>
    public Action Changed { get; set; } = () => { };

    public Task<PaymentAccount?> FindAsync(CancellationToken cancellationToken) => Task.FromResult(Kept);

    public Task SaveAsync(PaymentAccount account, CancellationToken cancellationToken)
    {
        Kept = account;
        journal.Add("saved");
        Changed();
        return Task.CompletedTask;
    }

    public Task SetWaysAsync(PaymentWays ways, CancellationToken cancellationToken)
    {
        Kept = Kept! with { Ways = ways };
        journal.Add("ways");
        return Task.CompletedTask;
    }

    public Task RemoveAsync(CancellationToken cancellationToken)
    {
        Kept = null;
        journal.Add("removed");
        Changed();
        return Task.CompletedTask;
    }
}
