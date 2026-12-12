using SipatOnline.Tenancy.Application.Finance;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>The sales written by hand, and "add", "save" or "remove" in the journal it shares with the audit, to show what came first.</summary>
internal sealed class FakeDirectSaleStore(List<string> journal) : IDirectSaleStore
{
    private readonly Dictionary<Guid, DirectSale> rows = [];

    public DirectSale Only => rows.Values.Single();

    public int Count => rows.Count;

    public void Seed(params DirectSale[] sales)
    {
        foreach (var sale in sales) rows.Add(sale.Id, sale);
    }

    public Task<IReadOnlyList<DirectSale>> AllAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<DirectSale>>([.. rows.Values.OrderBy(sale => sale.Day).ThenBy(sale => sale.CreatedAt)]);

    public Task<DirectSale?> FindAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(rows.GetValueOrDefault(id));

    public Task AddAsync(DirectSale sale, CancellationToken cancellationToken)
    {
        rows.Add(sale.Id, sale);
        journal.Add("add");
        return Task.CompletedTask;
    }

    public Task SaveAsync(DirectSale sale, CancellationToken cancellationToken)
    {
        rows[sale.Id] = sale;
        journal.Add("save");
        return Task.CompletedTask;
    }

    public Task RemoveAsync(Guid id, CancellationToken cancellationToken)
    {
        rows.Remove(id);
        journal.Add("remove");
        return Task.CompletedTask;
    }
}
