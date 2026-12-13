namespace SipatOnline.Tenancy.Application.Market;

/// <summary>Where the companies of the market are kept.</summary>
public interface IMarketCompanyStore
{
    Task AddAsync(MarketCompany company, CancellationToken cancellationToken);

    /// <summary>False when there was no such company.</summary>
    Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>By name, up to <paramref name="take"/>.</summary>
    Task<IReadOnlyList<MarketCompany>> ListAsync(int take, CancellationToken cancellationToken);
}
