using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>
/// The partner whose manager is asking, at the partner's own address. The operation looking at a partner's panel is not
/// its manager, and a partner that is turned off (or still waits for approval) has nobody acting for it.
/// </summary>
public sealed class ActingPartner(PartnerReach reach, ICurrentActor actor, ITenantStore tenants)
{
    public async Task<Tenant?> ManagedAsync(CancellationToken cancellationToken)
    {
        var found = reach.Partner();
        if (!found.IsSuccess || !actor.IsInRole(PlatformRoles.PartnerManager)) return null;
        return await tenants.FindAsync(new TenantId(found.Value), cancellationToken) is { Kind: TenantKind.Partner, IsActive: true } partner ? partner : null;
    }
}
