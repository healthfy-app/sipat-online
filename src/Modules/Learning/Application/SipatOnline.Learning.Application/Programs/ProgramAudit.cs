using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>The audit line of a change to a training: who made it, or "system".</summary>
public sealed class ProgramAudit(ICurrentActor actor, IAuditTrail audit, TimeProvider clock)
{
    public Task WriteAsync(TenantId? tenantId, string action, string subjectType, Guid subjectId, CancellationToken cancellationToken) =>
        WriteAsync(tenantId, action, subjectType, subjectId, clock.GetUtcNow(), cancellationToken);

    public Task WriteAsync(TenantId? tenantId, string action, string subjectType, Guid subjectId, DateTimeOffset at, CancellationToken cancellationToken) =>
        audit.WriteAsync(new AuditRecord(actor.UserId ?? "system", tenantId, action, subjectType, subjectId.ToString("D"), at), cancellationToken);
}
