using SipatOnline.Tenancy.Application.Quotes;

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

    public Task<IReadOnlyList<QuoteRequest>> LatestAsync(int take, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<QuoteRequest>>([.. rows.OrderByDescending(row => row.RequestedAt).Take(take)]);
}
