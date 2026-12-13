using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Application.Market;

/// <summary>What the map draws of the market: how many companies each city has. The companies themselves come a page at a time.</summary>
public sealed class CountMarketCompanies(ICurrentActor actor, ITenantContext tenantContext, IMarketCompanyStore store)
    : IUseCase<CountMarketCompaniesQuery, IReadOnlyList<MarketCityCount>>
{
    public async Task<Result<IReadOnlyList<MarketCityCount>>> HandleAsync(CountMarketCompaniesQuery query, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext))
            return Result<IReadOnlyList<MarketCityCount>>.Failure(TenancyErrors.MarketForbidden);

        return Result<IReadOnlyList<MarketCityCount>>.Success(await store.CountAsync(query.Filter, cancellationToken));
    }
}
