using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Identity;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public static class PlacedSectorLinks
{
    /// <summary>
    /// Wherever a person is in a unit and a sector, that sector is one of that unit. Called after people are placed (one
    /// by one, in bulk, by the sheet), so the lists follow where the people really are.
    /// </summary>
    public static async Task LinkPlacedAsync(PlatformDbContext db, Guid tenantId, CancellationToken token)
    {
        var pairs = await db.Users.AsNoTracking()
            .Where(user => user.TenantId == tenantId && user.UnitId != null && user.SectorId != null)
            .Select(user => new { UnitId = user.UnitId!.Value, SectorId = user.SectorId!.Value })
            .Distinct()
            .ToListAsync(token);
        if (pairs.Count == 0) return;
        var known = (await db.CompanyUnitSectors.AsNoTracking().Where(link => link.TenantId == tenantId)
            .Select(link => new { link.UnitId, link.SectorId }).ToListAsync(token))
            .Select(link => (link.UnitId, link.SectorId)).ToHashSet();
        var missing = pairs.Where(pair => !known.Contains((pair.UnitId, pair.SectorId))).ToArray();
        if (missing.Length == 0) return;
        db.CompanyUnitSectors.AddRange(missing.Select(pair => new CompanyUnitSectorEntity { UnitId = pair.UnitId, SectorId = pair.SectorId, TenantId = tenantId }));
        await db.SaveChangesAsync(token);
    }
}
