using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Registry;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfUnitSectorStore(PlatformDbContext db) : IUnitSectorStore
{
    public Task<bool> UnitExistsAsync(TenantId tenant, Guid unitId, CancellationToken cancellationToken) =>
        db.CompanyUnits.OfCompany(tenant.Value).AnyAsync(unit => unit.Id == unitId, cancellationToken);

    public async Task<ISet<Guid>> SectorsOfAsync(TenantId tenant, Guid unitId, CancellationToken cancellationToken) =>
        (await db.CompanyUnitSectors.OfCompany(tenant.Value).Where(link => link.UnitId == unitId)
            .Select(link => link.SectorId).ToListAsync(cancellationToken)).ToHashSet();

    // two people putting the same sector in the unit at the same moment want the same thing: the second changes nothing
    public Task LinkAsync(TenantId tenant, Guid unitId, IReadOnlyCollection<Guid> sectorIds, CancellationToken cancellationToken)
    {
        var sectors = sectorIds.ToArray();
        return db.Database.ExecuteSqlAsync($"""
            INSERT INTO identity."CompanyUnitSectors" ("UnitId", "SectorId", "TenantId")
            SELECT {unitId}, sector, {tenant.Value} FROM unnest({sectors}) AS sector
            ON CONFLICT DO NOTHING
            """, cancellationToken);
    }

    public Task UnlinkAsync(TenantId tenant, Guid unitId, Guid sectorId, CancellationToken cancellationToken) =>
        db.CompanyUnitSectors.OfCompany(tenant.Value).Where(link => link.UnitId == unitId && link.SectorId == sectorId)
            .ExecuteDeleteAsync(cancellationToken);

    public Task<int> PeopleInAsync(TenantId tenant, Guid unitId, Guid sectorId, CancellationToken cancellationToken) =>
        db.Users.OfCompany(tenant.Value).CountAsync(user => user.UnitId == unitId && user.SectorId == sectorId, cancellationToken);
}
