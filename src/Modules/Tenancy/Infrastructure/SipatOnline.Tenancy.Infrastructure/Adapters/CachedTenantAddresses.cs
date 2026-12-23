using SipatOnline.Tenancy.Application.Addresses;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Infrastructure.Adapters;

/// <summary>The addresses from the database, each remembered for a few seconds (<see cref="TenantHostCache"/>).</summary>
public sealed class CachedTenantAddresses(ITenantStore tenants, TenantHostCache cache) : ITenantAddresses
{
    public async Task<HostTenant?> OwnerOfAsync(string subdomain, CancellationToken cancellationToken)
    {
        var key = TenantKey.Create(subdomain);
        if (!key.IsSuccess) return null;
        return await cache.GetActiveAsync(
            key.Value.Value,
            async token => await tenants.FindByKeyAsync(key.Value, token) is { IsActive: true } found
                ? new HostTenant(found.Id, found.Kind)
                : null,
            cancellationToken);
    }
}
