using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>The lists of every company are only for the operation, and only outside any company.</summary>
public sealed class PlatformOperatorCheck(ICurrentActor actor, ITenantContext tenantContext)
{
    public bool Allowed => actor.IsInRole(PlatformRoles.PlatformOperator) && tenantContext.CurrentTenantId is null;

    public string? ActorId => actor.UserId;
}
