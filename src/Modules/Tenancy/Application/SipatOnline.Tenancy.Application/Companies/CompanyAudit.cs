using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>The record of what the operator did to a company.</summary>
internal static class CompanyAudit
{
    /// <summary>Written before the save, so that the record and the change go to the database together.</summary>
    public static Task WriteCompanyChangeAsync(this IAuditTrail audit, ICurrentActor actor, Guid companyId, string action, TimeProvider clock,
        CancellationToken cancellationToken) =>
        audit.WriteAsync(new AuditRecord(actor.UserId ?? AuditActors.System, new TenantId(companyId), action, "tenant", companyId.ToString("D"),
            clock.GetUtcNow()), cancellationToken);

    /// <summary>The same record, with what changed.</summary>
    public static Task WriteCompanyChangeAsync(this IAuditTrail audit, ICurrentActor actor, Guid companyId, string action, TimeProvider clock,
        string? detail, CancellationToken cancellationToken) =>
        audit.WriteAsync(new AuditRecord(actor.UserId ?? AuditActors.System, new TenantId(companyId), action, "tenant", companyId.ToString("D"),
            clock.GetUtcNow(), detail), cancellationToken);
}
