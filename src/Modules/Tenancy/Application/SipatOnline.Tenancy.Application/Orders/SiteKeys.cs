using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>The addresses of the companies, for a buyer who chooses one: the operation's own and those in use are not to be had.</summary>
public sealed class SiteKeys(ITenantStore tenants, IPortalAddresses addresses)
{
    public async Task<bool> IsTakenAsync(TenantKey key, CancellationToken cancellationToken) =>
        addresses.IsOperation(key.Value) || await tenants.FindByKeyAsync(key, cancellationToken) is not null;
}
