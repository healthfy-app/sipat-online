using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Application.Market;

/// <summary>The operation reads the companies it wrote down as market, a page at a time.</summary>
public sealed class ListMarketCompanies(ICurrentActor actor, ITenantContext tenantContext, IMarketCompanyStore store)
    : IUseCase<ListMarketCompaniesQuery, MarketCompanyPage>
{
    public async Task<Result<MarketCompanyPage>> HandleAsync(ListMarketCompaniesQuery query, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext))
            return Result<MarketCompanyPage>.Failure(TenancyErrors.MarketForbidden);

        return Result<MarketCompanyPage>.Success(await store.ListAsync(query with { Skip = Math.Max(0, query.Skip) }, MarketCompanyRules.Page, cancellationToken));
    }
}
