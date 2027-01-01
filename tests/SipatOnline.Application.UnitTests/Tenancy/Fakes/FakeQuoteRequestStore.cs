using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Quotes;
using SipatOnline.Tenancy.Domain.Quotes;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

internal sealed class FakeQuoteRequestStore : IQuoteRequestStore
{
    private readonly List<QuoteRequest> rows = [];

    public Task AddAsync(QuoteRequest request, CancellationToken cancellationToken)
    {
        rows.Add(request);
        return Task.CompletedTask;
    }

    public Task<QuoteRequest?> FindAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(rows.SingleOrDefault(row => row.Id == id));

    public Task<Page<QuoteRequest>> PageAsync(string? search, DateTimeOffset? since, PageRequest page, ColumnOrder<QuoteColumn> order, CancellationToken cancellationToken)
    {
        var found = rows.Where(row => since is null || row.RequestedAt >= since).ToList();
        return Task.FromResult(page.Of<QuoteRequest>([.. found.OrderByDescending(row => row.RequestedAt).Skip(page.Offset).Take(page.Limit)], found.Count));
    }

    public Task<QuoteTotals> TotalsAsync(string? search, DateTimeOffset since, CancellationToken cancellationToken) =>
        Task.FromResult(new QuoteTotals(rows.Count, rows.Count(row => row.RequestedAt >= since), rows.Sum(row => (long)row.People)));
}
