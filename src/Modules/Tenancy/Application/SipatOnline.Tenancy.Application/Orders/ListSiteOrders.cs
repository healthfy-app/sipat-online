using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Entries;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// The operation reads the sales of the site: the newest first, up to the last 500, each with the company of the customer
/// whose CNPJ bought before it, as Pendentes shows them. A purchase by card or Pix never waits at the door, so this is where
/// the operation finds it to join it to that company.
/// </summary>
public sealed class ListSiteOrders(ICurrentActor actor, ITenantContext tenantContext, ISiteOrderStore orders, EntryLines lines)
    : IUseCase<ListSiteOrdersQuery, IReadOnlyList<EntryLine>>
{
    private const int Latest = 500;

    public async Task<Result<IReadOnlyList<EntryLine>>> HandleAsync(ListSiteOrdersQuery query, CancellationToken cancellationToken) =>
        PlatformOperation.IsAsking(actor, tenantContext)
            ? Result<IReadOnlyList<EntryLine>>.Success(await lines.OfAsync(await orders.LatestAsync(Latest, cancellationToken), cancellationToken))
            : Result<IReadOnlyList<EntryLine>>.Failure(SiteOrderErrors.ListForbidden);
}
