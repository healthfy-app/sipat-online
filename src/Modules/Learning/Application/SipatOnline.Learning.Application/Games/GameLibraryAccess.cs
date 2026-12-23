using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Games;

/// <summary>
/// Who changes the game library: the operation outside any company, or a route that already let the company in
/// (<see cref="CatalogAccessGrant"/>). Every change leaves its audit line.
/// </summary>
public sealed class GameLibraryAccess(ITenantContext tenantContext, ICurrentActor actor, CatalogAccessGrant grant, IAuditTrail audit, TimeProvider clock)
{
    /// <summary>The operation, or a route that let the company in to <paramref name="what"/> on <paramref name="on"/> alone.</summary>
    public Result<bool> Allowed(CatalogPermission what, Guid? on) =>
        grant.Covers(what, on) ? Result<bool>.Success(true) : Operation();

    /// <summary>The operation outside any company: the whole library is its.</summary>
    public Result<bool> Operation() =>
        actor.IsInRole(PlatformRoles.PlatformOperator) && tenantContext.CurrentTenantId is null
            ? Result<bool>.Success(true)
            : Result<bool>.Failure(CatalogErrors.Forbidden);

    public Guid? AuthorId => Guid.TryParse(actor.UserId, out var author) ? author : null;

    public DateTimeOffset Now => clock.GetUtcNow();

    public Task WriteAsync(string action, string subjectType, Guid subjectId, CancellationToken cancellationToken) =>
        WriteAsync(action, subjectType, subjectId.ToString("D"), cancellationToken);

    /// <summary>The audit line under the company the request runs in (none for the operation outside any company).</summary>
    public Task WriteAsync(string action, string subjectType, string subjectId, CancellationToken cancellationToken) =>
        audit.WriteAsync(
            new AuditRecord(actor.UserId!, tenantContext.CurrentTenantId, action, subjectType, subjectId, clock.GetUtcNow()), cancellationToken);
}
