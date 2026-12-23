using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.BuildingBlocks.Application;

/// <summary>
/// The line a change leaves in the history, with what is the same in all of them filled in here: who is asking (the platform
/// itself, when nobody is signed in) and when. Keep it with the change, by <see cref="AuditedChange"/>.
/// </summary>
public sealed class AuditLines(ICurrentActor actor, ITenantContext tenants, TimeProvider clock)
{
    /// <summary>In the company of the request: none, for the operation on its own address.</summary>
    public AuditRecord Here(string action, string subjectType, string subjectId, string? detail = null) =>
        In(tenants.CurrentTenantId, action, subjectType, subjectId, detail);

    /// <summary>The same, on one thing by its id.</summary>
    public AuditRecord Here(string action, string subjectType, Guid subjectId, string? detail = null) =>
        Here(action, subjectType, subjectId.ToString("D"), detail);

    /// <summary>In the company the change is of, whatever the address of the request; null when it is of none.</summary>
    public AuditRecord In(TenantId? company, string action, string subjectType, string subjectId, string? detail = null) =>
        new(actor.UserId ?? AuditActors.System, company, action, subjectType, subjectId, clock.GetUtcNow(), detail);

    /// <summary>The same, on one thing by its id.</summary>
    public AuditRecord In(TenantId? company, string action, string subjectType, Guid subjectId, string? detail = null) =>
        In(company, action, subjectType, subjectId.ToString("D"), detail);
}
