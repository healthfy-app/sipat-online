using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public static class PlacedSectorLinks
{
    /// <summary>
    /// Wherever a person is in a unit and a sector, that sector is one of that unit. Called after people are placed (one
    /// by one, in bulk, by the sheet), so the lists follow where the people really are. The people are already saved, and
    /// two placements at the same moment that need the same pair make it once.
    /// </summary>
    public static Task LinkPlacedAsync(PlatformDbContext db, Guid tenantId, CancellationToken token) =>
        db.Database.ExecuteSqlAsync($"""
            INSERT INTO identity."CompanyUnitSectors" ("UnitId", "SectorId", "TenantId")
            SELECT DISTINCT "UnitId", "SectorId", "TenantId" FROM identity."Users"
            WHERE "TenantId" = {tenantId} AND "UnitId" IS NOT NULL AND "SectorId" IS NOT NULL
            ON CONFLICT DO NOTHING
            """, token);
}
