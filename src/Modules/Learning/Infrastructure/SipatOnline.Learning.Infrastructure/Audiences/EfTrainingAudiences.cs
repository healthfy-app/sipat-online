using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Infrastructure.Persistence.Learning.Audiences;
using SipatOnline.Learning.Application.Audiences;
using SipatOnline.Learning.Domain.Audiences;

namespace SipatOnline.Learning.Infrastructure.Audiences;

/// <summary>The groups marked on the trainings of a company, and its units, sectors and people, read and written in PostgreSQL.</summary>
public sealed class EfTrainingAudiences(PlatformDbContext db) : ITrainingAudiences
{
    public Task<IReadOnlyDictionary<Guid, TrainingAudience>> OfAsync(Guid tenantId, IReadOnlyCollection<Guid> sipatIds, CancellationToken token) =>
        OfAsync(db, tenantId, sipatIds, token);

    /// <summary>The audience of each training asked for; one with no group comes as the whole company.</summary>
    public static async Task<IReadOnlyDictionary<Guid, TrainingAudience>> OfAsync(PlatformDbContext db, Guid tenantId, IReadOnlyCollection<Guid> sipatIds, CancellationToken token)
    {
        var rows = await db.SipatEventTargets.AsNoTracking()
            .OfCompany(tenantId).Where(row => sipatIds.Contains(row.SipatEventId)).ToListAsync(token);
        return sipatIds.Distinct().ToDictionary(id => id, id => new TrainingAudience(
            rows.Where(row => row.SipatEventId == id).Select(row => new AudienceTarget(row.UnitId, row.SectorId)).ToArray()));
    }

    public Task<int> ActiveUnitsAsync(Guid tenantId, IReadOnlyCollection<Guid> unitIds, CancellationToken token) =>
        db.CompanyUnits.CountAsync(item => unitIds.Contains(item.Id) && item.TenantId == tenantId && item.IsActive, token);

    public Task<int> ActiveSectorsAsync(Guid tenantId, IReadOnlyCollection<Guid> sectorIds, CancellationToken token) =>
        db.CompanySectors.CountAsync(item => sectorIds.Contains(item.Id) && item.TenantId == tenantId && item.IsActive, token);

    public async Task<bool> ReplaceAsync(Guid tenantId, Guid sipatId, IReadOnlyCollection<AudienceTarget> wanted, CancellationToken token)
    {
        var rows = await db.SipatEventTargets.Where(row => row.SipatEventId == sipatId).ToListAsync(token);
        var before = rows.Select(row => new AudienceTarget(row.UnitId, row.SectorId)).ToArray();
        var left = rows.Where(row => !wanted.Contains(new AudienceTarget(row.UnitId, row.SectorId))).ToArray();
        var come = Rows(tenantId, sipatId, wanted.Where(target => !before.Contains(target))).ToArray();
        db.SipatEventTargets.RemoveRange(left);
        db.SipatEventTargets.AddRange(come);
        return left.Length + come.Length > 0;
    }

    public async Task<IReadOnlyList<PlacedPerson>> PeopleAsync(Guid tenantId, PeopleScope scope, CancellationToken token) =>
        await db.People(tenantId).AsNoTracking().Where(user => user.IsActive).Within(scope)
            .Select(user => new PlacedPerson(user.Id, user.UnitId, user.SectorId))
            .ToListAsync(token);

    public Task<Page<PersonInPlace>> NamedAsync(Guid tenantId, IReadOnlyCollection<Guid> people, ListAsked list, CancellationToken token) =>
        db.People(tenantId).Where(user => people.Contains(user.Id)).InPlaceAsync(db, list, token);

    private static IEnumerable<SipatEventTargetEntity> Rows(Guid tenant, Guid sipatId, IEnumerable<AudienceTarget> targets) =>
        targets.Select(target => new SipatEventTargetEntity
        {
            Id = Guid.NewGuid(),
            SipatEventId = sipatId,
            TenantId = tenant,
            UnitId = target.UnitId,
            SectorId = target.SectorId
        });
}
