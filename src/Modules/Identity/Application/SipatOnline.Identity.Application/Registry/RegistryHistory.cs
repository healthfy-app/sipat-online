using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>Writes to the history what was done to the lists; it goes in the same save as the change.</summary>
public sealed class RegistryHistory(ICurrentActor actor, ITenantContext tenantContext, IAuditTrail audit, TimeProvider clock)
{
    public Task WriteAsync(string action, RegistryKind? kind, string subject, CancellationToken cancellationToken) =>
        Write(action, kind is null ? "registry" : kind == RegistryKind.Unit ? "company_unit" : "company_sector", subject, cancellationToken);

    /// <summary>Whoever coordinated a unit that is gone does not any more, and the history says it.</summary>
    public Task CoordinationEndedAsync(Guid coordinator, Guid unitId, CancellationToken cancellationToken) =>
        Write(UserAuditActions.CoordinationRemoved, "user", $"{coordinator:D}:{unitId:D}", cancellationToken);

    private Task Write(string action, string subjectType, string subject, CancellationToken cancellationToken) =>
        audit.WriteAsync(new AuditRecord(actor.UserId ?? AuditActors.System, tenantContext.CurrentTenantId, action, subjectType, subject, clock.GetUtcNow()), cancellationToken);
}
