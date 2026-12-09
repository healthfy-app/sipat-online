using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Team;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Identity;

namespace SipatOnline.Identity.Infrastructure.Persistence;

/// <summary>The coordination rows of a company, changed in the request's context and saved by <see cref="SaveAsync"/>.</summary>
public sealed class EfCoordinationStore(PlatformDbContext db, UnitCoordination coordination, TimeProvider clock) : ICoordinationStore
{
    public async Task<IReadOnlyList<Guid>> CoordinatedAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken) =>
        (await db.UnitCoordinators.Where(item => item.TenantId == tenantId.Value && item.UserId == userId).ToListAsync(cancellationToken))
            .Select(row => row.UnitId).ToArray();

    public async Task<IReadOnlySet<Guid>> ActiveUnitsAsync(TenantId tenantId, CancellationToken cancellationToken) =>
        (await db.CompanyUnits.AsNoTracking().Where(unit => unit.TenantId == tenantId.Value && unit.IsActive)
            .Select(unit => unit.Id).ToListAsync(cancellationToken)).ToHashSet();

    public async Task<IReadOnlySet<(Guid UserId, Guid UnitId)>> LinksAsync(
        TenantId tenantId,
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken) =>
        (await db.UnitCoordinators.AsNoTracking().Where(item => item.TenantId == tenantId.Value && userIds.Contains(item.UserId))
            .Select(item => new { item.UserId, item.UnitId }).ToListAsync(cancellationToken))
            .Select(item => (item.UserId, item.UnitId)).ToHashSet();

    public void Give(TenantId tenantId, Guid userId, Guid unitId, Guid? givenBy) => db.UnitCoordinators.Add(new UnitCoordinatorEntity
    {
        UserId = userId,
        UnitId = unitId,
        TenantId = tenantId.Value,
        CreatedAt = clock.GetUtcNow(),
        CreatedBy = givenBy
    });

    /// <summary>Takes the rows <see cref="CoordinatedAsync"/> read for the company, which the context still tracks.</summary>
    public Task TakeAsync(TenantId tenantId, Guid userId, IReadOnlyCollection<Guid> unitIds, CancellationToken cancellationToken)
    {
        db.UnitCoordinators.RemoveRange(db.UnitCoordinators.Local.Where(row => row.UserId == userId && unitIds.Contains(row.UnitId)).ToArray());
        return Task.CompletedTask;
    }

    public async Task EndSessionsAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken) =>
        (await db.People(tenantId.Value).SingleAsync(user => user.Id == userId, cancellationToken)).SecurityStamp = CompanyLevels.NewStamp();

    public Task SaveAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    public Task<IReadOnlyList<CoordinatedUnit>> UnitsOfAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken) =>
        coordination.UnitsOfAsync(tenantId.Value, userId, cancellationToken);
}
