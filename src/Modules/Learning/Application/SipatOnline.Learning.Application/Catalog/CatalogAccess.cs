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
    IAuditTrail auditTrail,
    TimeProvider timeProvider)
{
    /// <summary>A route that let the company in to <paramref name="what"/> on <paramref name="on"/> alone, or else the operation.</summary>
    public Result<bool> Allowed(CatalogPermission what, Guid? on) =>
        grant.Covers(what, on) ? Result<bool>.Success(true) : Operation();

    /// <summary>The operation outside any company: the whole catalog is its.</summary>
    public Result<bool> Operation() =>
        PlatformOperation.IsAsking(currentActor, tenantContext)
            ? Result<bool>.Success(true)
            : Result<bool>.Failure(CatalogErrors.Forbidden);

    /// <summary>The company the request runs in, if any.</summary>
    public Guid? CurrentCompanyId => tenantContext.CurrentTenantId?.Value;

    /// <summary>The actor as written in the request (null when nobody is signed in).</summary>
    public string? UserId => currentActor.UserId;

    /// <summary>The actor as whoever made something is kept (null when nobody is signed in).</summary>
    public Guid? AuthorId => Guid.TryParse(currentActor.UserId, out var author) ? author : null;

    public DateTimeOffset Now => timeProvider.GetUtcNow();

    /// <summary>The audit line of a change by the current actor, now, under the company the request runs in.</summary>
    public AuditRecord Line(string action, string entityType, Guid entityId) => Line(action, entityType, entityId.ToString("D"));

    /// <summary>The same, for what has no id of its own: a plan, or a queue.</summary>
    public AuditRecord Line(string action, string entityType, string entity) =>
        new(currentActor.UserId!, tenantContext.CurrentTenantId, action, entityType, entity, timeProvider.GetUtcNow());

    /// <summary>The same, for what is changed in bulk: one by its id, many by how many they are ("12 games").</summary>
    public AuditRecord Line(string action, string entityType, IReadOnlyList<Guid> entityIds, string many) =>
        Line(action, entityType, entityIds.Count == 1 ? entityIds[0].ToString("D") : $"{entityIds.Count} {many}");

    /// <summary>
    /// The audit line of a change by <paramref name="actorId"/> at <paramref name="at"/>, under the company the request runs in
    /// (none for the operation outside any company), so a company's own changes show in its audit.
    /// </summary>
    public Task WriteAsync(
        string actorId, string action, string entityType, Guid entityId, DateTimeOffset at, CancellationToken cancellationToken) =>
        auditTrail.WriteAsync(
            new AuditRecord(actorId, tenantContext.CurrentTenantId, action, entityType, entityId.ToString("D"), at), cancellationToken);
}
