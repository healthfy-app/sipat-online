namespace SipatOnline.Tenancy.Application.Market;

/// <summary>Where the companies of the market are kept.</summary>
public interface IMarketCompanyStore
{
    Task AddAsync(IReadOnlyCollection<MarketCompany> companies, CancellationToken cancellationToken);

    /// <summary>The companies these cities have already.</summary>
    Task<IReadOnlyList<MarketCompanyName>> NamesInAsync(IReadOnlyCollection<int> cityCodes, CancellationToken cancellationToken);

    /// <summary>False when there was no such company.</summary>
    Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>How many each city has, the ones with none left out.</summary>
    Task<IReadOnlyList<MarketCityCount>> CountAsync(CancellationToken cancellationToken);

    /// <summary>By name, up to <paramref name="take"/>.</summary>
    Task<MarketCompanyPage> ListAsync(ListMarketCompaniesQuery query, int take, CancellationToken cancellationToken);
}
