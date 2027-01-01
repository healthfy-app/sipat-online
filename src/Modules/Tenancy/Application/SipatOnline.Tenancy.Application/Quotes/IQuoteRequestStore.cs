using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Domain.Quotes;

namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>Where the quotes made on the site are kept.</summary>
public interface IQuoteRequestStore
{
    Task AddAsync(QuoteRequest request, CancellationToken cancellationToken);

    Task<QuoteRequest?> FindAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// The quotes the search finds, in the order asked; with nothing typed, every one. One whose e-mail was given up reads as
    /// not sent (<see cref="Domain.Quotes.QuoteRequestRules.HeldDelivery"/>).
    /// </summary>
    /// <param name="since">With a moment, only the ones made since then.</param>
    Task<Page<QuoteRequest>> PageAsync(string? search, DateTimeOffset? since, PageRequest page, ColumnOrder<QuoteColumn> order, CancellationToken cancellationToken);

    /// <summary>What there is to say of all the quotes the search finds; recent are the ones made since then.</summary>
    Task<QuoteTotals> TotalsAsync(string? search, DateTimeOffset since, CancellationToken cancellationToken);
}
