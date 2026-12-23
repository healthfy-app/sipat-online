using Microsoft.EntityFrameworkCore;
using SipatOnline.Identity.Application.Registry;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfUnitSectorStore(PlatformDbContext db) : IUnitSectorStore
{
    public Task<bool> UnitExistsAsync(Guid tenant, Guid unitId, CancellationToken cancellationToken) =>
        db.CompanyUnits.OfCompany(tenant).AnyAsync(unit => unit.Id == unitId, cancellationToken);

    public async Task<ISet<Guid>> SectorsOfAsync(Guid unitId, CancellationToken cancellationToken) =>
        (await db.CompanyUnitSectors.Where(link => link.UnitId == unitId).Select(link => link.SectorId).ToListAsync(cancellationToken)).ToHashSet();

    public void Link(Guid tenant, Guid unitId, Guid sectorId) =>
        db.CompanyUnitSectors.Add(new CompanyUnitSectorEntity { UnitId = unitId, SectorId = sectorId, TenantId = tenant });

    public async Task<bool> UnlinkAsync(Guid tenant, Guid unitId, Guid sectorId, CancellationToken cancellationToken)
    {
        var link = await db.CompanyUnitSectors.OfCompany(tenant).SingleOrDefaultAsync(item => item.UnitId == unitId && item.SectorId == sectorId, cancellationToken);
        if (link is null) return false;
        db.CompanyUnitSectors.Remove(link);
        return true;
    }

    public Task<int> PeopleInAsync(Guid tenant, Guid unitId, Guid sectorId, CancellationToken cancellationToken) =>
        db.Users.OfCompany(tenant).CountAsync(user => user.UnitId == unitId && user.SectorId == sectorId, cancellationToken);
}
