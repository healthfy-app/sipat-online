using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>Who changes a company's learning, and when, for the audit trail.</summary>
public sealed class DistributionAudit(IAuditTrail audit, ICurrentActor actor, TimeProvider clock)
{
    public string? UserId => actor.UserId;

    public DateTimeOffset Now => clock.GetUtcNow();

    public Task WriteAsync(AuditRecord record, CancellationToken token) => audit.WriteAsync(record, token);
}
