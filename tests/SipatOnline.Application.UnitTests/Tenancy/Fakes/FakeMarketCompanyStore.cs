using SipatOnline.Tenancy.Application.Market;
using SipatOnline.Tenancy.Domain.Market;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>The companies of the market in memory; every write is noted in the journal. Reading a page or the counts is not its business.</summary>
internal sealed class FakeMarketCompanyStore(List<string> journal, params MarketCompany[] companies) : IMarketCompanyStore
{
    private readonly List<MarketCompany> kept = [.. companies];

    public IReadOnlyList<MarketCompany> Kept => kept;

    public Task<MarketCompany?> FindAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(kept.SingleOrDefault(item => item.Id == id));

    public Task AddAsync(IReadOnlyCollection<MarketCompany> companies, CancellationToken cancellationToken)
    {
        journal.Add("add:" + companies.Count);
        kept.AddRange(companies);
        return Task.CompletedTask;
    }

    public Task<int> CompleteAsync(IReadOnlyCollection<MarketCompany> companies, CancellationToken cancellationToken)
    {
        journal.Add("complete:" + companies.Count);
        return Task.FromResult(companies.Count(item => item.Figures?.Employees is not null));
    }

    public Task<bool> ChangeEmployeesAsync(Guid id, int? employees, MarketCompanySize size, CancellationToken cancellationToken)
    {
        journal.Add("employees");
        var at = kept.FindIndex(item => item.Id == id);
        if (at >= 0) kept[at] = kept[at] with { Size = size, Figures = (kept[at].Figures ?? new MarketFigures()) with { Employees = employees } };
        return Task.FromResult(at >= 0);
    }

    public Task<IReadOnlyList<MarketCompanyName>> ThereAsync(IReadOnlyCollection<MarketCompanyName> names, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<MarketCompanyName>>([.. kept.Select(MarketCompanyName.Of).Intersect(names)]);

    public Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken)
    {
        journal.Add("remove");
        return Task.FromResult(kept.RemoveAll(item => item.Id == id) > 0);
    }

    public Task<IReadOnlyList<MarketCityCount>> CountAsync(MarketFilter filter, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<MarketCompanyPage> ListAsync(ListMarketCompaniesQuery query, int take, CancellationToken cancellationToken) => throw new NotSupportedException();
}
