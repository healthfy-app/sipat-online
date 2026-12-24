using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Team;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Identity.Infrastructure.Persistence;

/// <summary>The coordination rows of a company. What is given and taken is saved with the transaction of whoever asks.</summary>
public sealed class EfCoordinationStore(PlatformDbContext db, TimeProvider clock) : ICoordinationStore
{
    public async Task<IReadOnlySet<CoordinationLink>> LinksAsync(
        TenantId tenantId,
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken) =>
        (await Rows(tenantId, userIds).AsNoTracking().Select(row => new { row.UserId, row.UnitId }).ToListAsync(cancellationToken))
            .Select(row => new CoordinationLink(row.UserId, row.UnitId)).ToHashSet();

    public async Task<IReadOnlyCollection<CoordinationLink>> OfUnitAsync(TenantId tenantId, Guid unitId, CancellationToken cancellationToken) =>
        await db.UnitCoordinators.AsNoTracking().OfCompany(tenantId.Value).Where(row => row.UnitId == unitId)
            .Select(row => new CoordinationLink(row.UserId, row.UnitId)).ToListAsync(cancellationToken);

    public async Task<IReadOnlySet<Guid>> ActiveUnitsAsync(TenantId tenantId, CancellationToken cancellationToken) =>
        (await db.CompanyUnits.AsNoTracking().OfCompany(tenantId.Value).Where(unit => unit.IsActive)
            .Select(unit => unit.Id).ToListAsync(cancellationToken)).ToHashSet();

    public void Give(TenantId tenantId, IReadOnlyCollection<CoordinationLink> links, Guid? givenBy)
    {
        var now = clock.GetUtcNow();
        db.UnitCoordinators.AddRange(links.Select(link => new UnitCoordinatorEntity
        {
            UserId = link.UserId,
            UnitId = link.UnitId,
            TenantId = tenantId.Value,
            CreatedAt = now,
            CreatedBy = givenBy
        }));
    }

    public async Task TakeAsync(TenantId tenantId, IReadOnlyCollection<CoordinationLink> links, CancellationToken cancellationToken)
    {
        if (links.Count == 0) return;
        var rows = await Rows(tenantId, links.Select(link => link.UserId).Distinct().ToArray()).ToListAsync(cancellationToken);
        db.UnitCoordinators.RemoveRange(rows.Where(row => links.Contains(new CoordinationLink(row.UserId, row.UnitId))));
    }

    public async Task<IReadOnlyCollection<CoordinationLink>> TakeAllAsync(
        TenantId tenantId,
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken)
    {
        var rows = await Rows(tenantId, userIds).ToListAsync(cancellationToken);
        db.UnitCoordinators.RemoveRange(rows);
        return rows.Select(row => new CoordinationLink(row.UserId, row.UnitId)).ToArray();
    }

    public async Task EndSessionsAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken) =>
        (await db.People(tenantId.Value).SingleAsync(user => user.Id == userId, cancellationToken)).SecurityStamp = CompanyLevels.NewStamp();

    public Task<IReadOnlyList<CoordinatedUnit>> UnitsOfAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken) =>
        db.UnitsOfAsync(tenantId, userId, cancellationToken);

    private IQueryable<UnitCoordinatorEntity> Rows(TenantId tenantId, IReadOnlyCollection<Guid> userIds) =>
        db.UnitCoordinators.OfCompany(tenantId.Value).Where(row => userIds.Contains(row.UserId));
}
