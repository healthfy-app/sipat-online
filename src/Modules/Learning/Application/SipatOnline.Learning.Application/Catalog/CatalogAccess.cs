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

    public DateTimeOffset Now => timeProvider.GetUtcNow();

    /// <summary>The audit line of a change by the current actor, now, under the company the request runs in.</summary>
    public AuditRecord Line(string action, string entityType, Guid entityId) =>
        new(currentActor.UserId!, tenantContext.CurrentTenantId, action, entityType, entityId.ToString("D"), timeProvider.GetUtcNow());

    /// <summary>The audit line of a change, by the current actor, now.</summary>
    public Task WriteAsync(string action, string entityType, Guid entityId, CancellationToken cancellationToken) =>
        WriteAsync(currentActor.UserId!, action, entityType, entityId, timeProvider.GetUtcNow(), cancellationToken);

    /// <summary>
    /// The audit line of a change by <paramref name="actorId"/> at <paramref name="at"/>, under the company the request runs in
    /// (none for the operation outside any company), so a company's own changes show in its audit.
    /// </summary>
    public Task WriteAsync(
        string actorId, string action, string entityType, Guid entityId, DateTimeOffset at, CancellationToken cancellationToken) =>
        auditTrail.WriteAsync(
            new AuditRecord(actorId, tenantContext.CurrentTenantId, action, entityType, entityId.ToString("D"), at), cancellationToken);
}
