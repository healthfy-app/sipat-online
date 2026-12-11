namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>Where the quotes made on the site are kept.</summary>
public interface IQuoteRequestStore
{
    Task AddAsync(QuoteRequest request, CancellationToken cancellationToken);

    /// <summary>The newest ones, up to <paramref name="take"/>.</summary>
    Task<IReadOnlyList<QuoteRequest>> LatestAsync(int take, CancellationToken cancellationToken);
}
