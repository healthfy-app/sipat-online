using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>The operation reads the sales of the site: the newest first, up to the last 500.</summary>
public sealed class ListSiteOrders(ICurrentActor actor, ITenantContext tenantContext, ISiteOrderStore orders)
    : IUseCase<ListSiteOrdersQuery, IReadOnlyList<SiteOrder>>
{
    private const int Latest = 500;

    public async Task<Result<IReadOnlyList<SiteOrder>>> HandleAsync(ListSiteOrdersQuery query, CancellationToken cancellationToken) =>
        PlatformOperation.IsAsking(actor, tenantContext)
            ? Result<IReadOnlyList<SiteOrder>>.Success(await orders.LatestAsync(Latest, cancellationToken))
            : Result<IReadOnlyList<SiteOrder>>.Failure(SiteOrderErrors.ListForbidden);
}
