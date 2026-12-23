using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Team;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Identity.Infrastructure.Persistence;

/// <summary>The units someone coordinates, by name, as both their session and the team page read them.</summary>
internal static class CoordinatedUnits
{
    public static async Task<IReadOnlyList<CoordinatedUnit>> UnitsOfAsync(
        this PlatformDbContext db, TenantId tenantId, Guid userId, CancellationToken cancellationToken) =>
        await (from item in db.UnitCoordinators.AsNoTracking().OfCompany(tenantId.Value)
               join unit in db.CompanyUnits.AsNoTracking() on item.UnitId equals unit.Id
               where item.UserId == userId
               orderby unit.Name
               select new CoordinatedUnit(unit.Id, unit.Name)).ToListAsync(cancellationToken);
}
