using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>Who takes care of partners (the operation, at its own address) and the record of what it does to them.</summary>
public sealed class PartnerDesk(ICurrentActor actor, ITenantContext tenantContext, IAuditTrail audit, TimeProvider clock)
{
    public bool IsOperation => PlatformOperation.IsAsking(actor, tenantContext);

    public Task WriteAsync(TenantId tenant, string action, string subjectType, Guid subject, CancellationToken cancellationToken) =>
        audit.WriteAsync(new AuditRecord(actor.UserId ?? AuditActors.System, tenant, action, subjectType, subject.ToString("D"), clock.GetUtcNow()),
            cancellationToken);
}
