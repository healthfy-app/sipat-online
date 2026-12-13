using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Application.Market;

/// <summary>The operation reads the companies it wrote down as market, to draw them on its map.</summary>
public sealed class ListMarketCompanies(ICurrentActor actor, ITenantContext tenantContext, IMarketCompanyStore store)
    : IUseCase<ListMarketCompaniesQuery, IReadOnlyList<MarketCompany>>
{
    public async Task<Result<IReadOnlyList<MarketCompany>>> HandleAsync(ListMarketCompaniesQuery query, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext))
            return Result<IReadOnlyList<MarketCompany>>.Failure(TenancyErrors.MarketForbidden);

        return Result<IReadOnlyList<MarketCompany>>.Success(await store.ListAsync(MarketCompanyRules.Listed, cancellationToken));
    }
}
