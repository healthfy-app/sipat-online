using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Audiences;

/// <summary>The audit line of a change of audience, by whoever made it, in the company of the request.</summary>
public sealed class AudienceAudit(ICurrentActor actor, ITenantContext tenantContext, IAuditTrail audit, TimeProvider clock)
{
    public Task WriteAsync(Guid sipatId, CancellationToken token) =>
        audit.WriteAsync(new AuditRecord(actor.UserId ?? AuditActors.System, tenantContext.CurrentTenantId, "sipats.audience_changed",
            "sipat_event", sipatId.ToString("D"), clock.GetUtcNow()), token);
}
