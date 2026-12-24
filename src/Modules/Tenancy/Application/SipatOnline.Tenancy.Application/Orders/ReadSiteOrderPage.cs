using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Entries;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// The sales of the site a page at a time, each with the company of the customer whose CNPJ bought before it, as Pendentes
/// shows them. A purchase by card or Pix never waits at the door, so this is where the operation finds it to join it to that
/// company.
/// </summary>
public sealed class ReadSiteOrderPage(ICurrentActor actor, ITenantContext tenantContext, ISiteOrderStore orders, EntryLines lines)
    : IUseCase<ReadSiteOrderPageQuery, Page<EntryLine>>
{
    public async Task<Result<Page<EntryLine>>> HandleAsync(ReadSiteOrderPageQuery query, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return SiteOrderErrors.ListForbidden;
        if (!query.Page.IsValid) return TenancyErrors.PageInvalid;

        var found = await orders.PageAsync(query.Filter, query.Page, cancellationToken);
        return Result<Page<EntryLine>>.Success(query.Page.Of(await lines.OfAsync(found.Items, cancellationToken), found.TotalCount));
    }
}
