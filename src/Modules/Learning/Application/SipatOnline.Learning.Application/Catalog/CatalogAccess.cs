using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Catalog;

/// <summary>
/// Who changes the operation's catalog: the operation outside any company, or a route that already let the company in
/// to one thing (<see cref="CatalogAccessGrant"/>). Also the actor, the clock and the audit line every change leaves.
/// </summary>
public sealed class CatalogAccess(
    ITenantContext tenantContext,
    ICurrentActor currentActor,
    CatalogAccessGrant grant,
    AuditLines lines,
    TimeProvider timeProvider)
{
    /// <summary>A route that let the company in to <paramref name="what"/> on <paramref name="on"/> alone, or else the operation.</summary>
    public Result<Done> Allowed(CatalogPermission what, Guid? on) =>
        grant.Covers(what, on) ? Done.Success : Operation();

    /// <summary>The operation outside any company: the whole catalog is its.</summary>
    public Result<Done> Operation() =>
        PlatformOperation.IsAsking(currentActor, tenantContext)
            ? Done.Success
            : CatalogErrors.Forbidden;

    /// <summary>The company the request runs in, if any.</summary>
    public Guid? CurrentCompanyId => tenantContext.CurrentTenantId?.Value;

    /// <summary>The actor as written in the request (null when nobody is signed in).</summary>
    public string? UserId => currentActor.UserId;

    /// <summary>The actor as whoever made something is kept (null when nobody is signed in).</summary>
    public Guid? AuthorId => Guid.TryParse(currentActor.UserId, out var author) ? author : null;

    public DateTimeOffset Now => timeProvider.GetUtcNow();

    /// <summary>The audit line of a change by the current actor, now, under the company the request runs in.</summary>
    public AuditRecord Line(string action, string entityType, Guid entityId, string? detail = null) =>
        lines.Here(action, entityType, entityId, detail);

    /// <summary>The same, for what has no id of its own: a plan, or a queue.</summary>
    public AuditRecord Line(string action, string entityType, string entity, string? detail = null) =>
        lines.Here(action, entityType, entity, detail);
}
