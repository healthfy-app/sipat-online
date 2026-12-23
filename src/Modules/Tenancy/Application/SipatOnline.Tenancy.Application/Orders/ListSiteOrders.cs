using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Entries;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// The sales of the site, the newest first, up to the last 500, for a screen that filters and searches among them by itself.
/// It goes when the screen asks for a page (<see cref="ReadSiteOrderPage"/>).
/// </summary>
public sealed class ListSiteOrders(ICurrentActor actor, ITenantContext tenantContext, ISiteOrderStore orders, EntryLines lines)
    : IUseCase<ListSiteOrdersQuery, IReadOnlyList<EntryLine>>
{
    private const int Latest = 500;

    public async Task<Result<IReadOnlyList<EntryLine>>> HandleAsync(ListSiteOrdersQuery query, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return SiteOrderErrors.ListForbidden;
        var latest = await orders.PageAsync(new SiteOrderFilter(), new PageRequest(0, Latest), cancellationToken);
        return Result<IReadOnlyList<EntryLine>>.Success(await lines.OfAsync(latest.Items, cancellationToken));
    }
}
