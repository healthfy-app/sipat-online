using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>The account of the boletos in memory; a save and a removal are noted in the journal shared with the audit.</summary>
internal sealed class FakeBoletoAccountStore(List<string> journal) : IBoletoAccountStore
{
    public bool CanKeep { get; set; } = true;

    public BoletoAccount? Kept { get; set; }

    public Task<BoletoAccount?> FindAsync(CancellationToken cancellationToken) => Task.FromResult(Kept);

    public Task SaveAsync(BoletoAccount account, CancellationToken cancellationToken)
    {
        Kept = account;
        journal.Add("saved");
        return Task.CompletedTask;
    }

    public Task RemoveAsync(CancellationToken cancellationToken)
    {
        Kept = null;
        journal.Add("removed");
        return Task.CompletedTask;
    }
}
