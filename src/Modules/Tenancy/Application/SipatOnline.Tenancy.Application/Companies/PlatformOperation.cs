using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>The operation itself, on its own address: neither a company's administrator nor the operator working inside a company.</summary>
internal static class PlatformOperation
{
    public static bool IsAsking(ICurrentActor actor, ITenantContext tenantContext) =>
        actor.IsInRole(PlatformRoles.PlatformOperator) && tenantContext.CurrentTenantId is null;
}
