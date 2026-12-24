using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>Where the quotes made on the site are kept.</summary>
public interface IQuoteRequestStore
{
    Task AddAsync(QuoteRequest request, CancellationToken cancellationToken);

    Task<QuoteRequest?> FindAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The quotes the search finds, the newest first; with nothing typed, every one.</summary>
    Task<Page<QuoteRequest>> PageAsync(string? search, PageRequest page, CancellationToken cancellationToken);

    /// <summary>What there is to say of all the quotes the search finds; recent are the ones made since then.</summary>
    Task<QuoteTotals> TotalsAsync(string? search, DateTimeOffset since, CancellationToken cancellationToken);
}
