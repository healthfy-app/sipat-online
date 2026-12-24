using SipatOnline.Tenancy.Domain.Market;

namespace SipatOnline.Tenancy.Application.Market;

/// <summary>Where the companies of the market are kept.</summary>
public interface IMarketCompanyStore
{
    Task<MarketCompany?> FindAsync(Guid id, CancellationToken cancellationToken);

    Task AddAsync(IReadOnlyCollection<MarketCompany> companies, CancellationToken cancellationToken);

    /// <summary>Writes in the companies that are there already, by name and city, only the figures each one lacks.</summary>
    Task<int> CompleteAsync(IReadOnlyCollection<MarketCompany> companies, CancellationToken cancellationToken);

    /// <summary>False when there was no such company.</summary>
    Task<bool> ChangeEmployeesAsync(Guid id, int? employees, MarketCompanySize size, CancellationToken cancellationToken);

    /// <summary>Of these, the ones that are on the map already.</summary>
    Task<IReadOnlyList<MarketCompanyName>> ThereAsync(IReadOnlyCollection<MarketCompanyName> names, CancellationToken cancellationToken);

    /// <summary>False when there was no such company.</summary>
    Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>How many the filter lets through in each city, the ones with none left out.</summary>
    Task<IReadOnlyList<MarketCityCount>> CountAsync(MarketFilter filter, CancellationToken cancellationToken);

    /// <summary>In the order asked for, up to <paramref name="take"/>.</summary>
    Task<MarketCompanyPage> ListAsync(ListMarketCompaniesQuery query, int take, CancellationToken cancellationToken);
}
