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
    public Result<bool> Allowed() =>
        grant.Granted || (actor.IsInRole(PlatformRoles.PlatformOperator) && tenantContext.CurrentTenantId is null)
            ? Result<bool>.Success(true)
            : Result<bool>.Failure(GameErrors.Forbidden);

    public Guid? AuthorId => Guid.TryParse(actor.UserId, out var author) ? author : null;

    public DateTimeOffset Now => clock.GetUtcNow();

    public Task WriteAsync(string action, string subjectType, Guid subjectId, CancellationToken cancellationToken) =>
        WriteAsync(action, subjectType, subjectId.ToString("D"), cancellationToken);

    public Task WriteAsync(string action, string subjectType, string subjectId, CancellationToken cancellationToken) =>
        audit.WriteAsync(new AuditRecord(actor.UserId!, null, action, subjectType, subjectId, clock.GetUtcNow()), cancellationToken);
}
