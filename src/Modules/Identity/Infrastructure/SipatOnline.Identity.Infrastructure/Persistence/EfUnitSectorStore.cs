using Microsoft.EntityFrameworkCore;
using SipatOnline.Identity.Application.Registry;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Identity;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfUnitSectorStore(PlatformDbContext db) : IUnitSectorStore
{
    public Task<bool> UnitExistsAsync(Guid tenant, Guid unitId, CancellationToken cancellationToken) =>
        db.CompanyUnits.AnyAsync(unit => unit.Id == unitId && unit.TenantId == tenant, cancellationToken);

    public async Task<ISet<Guid>> SectorsOfAsync(Guid unitId, CancellationToken cancellationToken) =>
        (await db.CompanyUnitSectors.Where(link => link.UnitId == unitId).Select(link => link.SectorId).ToListAsync(cancellationToken)).ToHashSet();

    public void Link(Guid tenant, Guid unitId, Guid sectorId) =>
        db.CompanyUnitSectors.Add(new CompanyUnitSectorEntity { UnitId = unitId, SectorId = sectorId, TenantId = tenant });

    public async Task<bool> UnlinkAsync(Guid tenant, Guid unitId, Guid sectorId, CancellationToken cancellationToken)
    {
        var link = await db.CompanyUnitSectors.SingleOrDefaultAsync(item => item.UnitId == unitId && item.SectorId == sectorId && item.TenantId == tenant, cancellationToken);
        if (link is null) return false;
        db.CompanyUnitSectors.Remove(link);
        return true;
    }

    public Task<int> PeopleInAsync(Guid tenant, Guid unitId, Guid sectorId, CancellationToken cancellationToken) =>
        db.Users.CountAsync(user => user.TenantId == tenant && user.UnitId == unitId && user.SectorId == sectorId, cancellationToken);
}
