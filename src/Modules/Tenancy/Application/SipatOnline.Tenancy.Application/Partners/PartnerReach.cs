using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>
/// The partner a request is for: its own address, asked by its manager or by the operation looking at it (its header).
/// A company's address, the operation's own pages or anyone else find no partner, and so nothing of its companies.
/// </summary>
public sealed class PartnerReach(ITenantContext tenant, ICurrentActor actor)
{
    public Result<Guid> Partner() =>
        tenant.PartnerPortalId is { } partner && tenant.CurrentTenantId == partner &&
        (actor.IsInRole(PlatformRoles.PartnerManager) || actor.IsInRole(PlatformRoles.PlatformOperator))
            ? Result<Guid>.Success(partner.Value)
            : Result<Guid>.Failure(PartnerErrors.PanelNotFound);
}
