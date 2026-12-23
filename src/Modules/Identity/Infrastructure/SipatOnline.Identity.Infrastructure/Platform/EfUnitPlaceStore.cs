using Microsoft.EntityFrameworkCore;
using SipatOnline.Identity.Application.Platform;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Identity.Infrastructure.Platform;

public sealed class EfUnitPlaceStore(PlatformDbContext db) : IUnitPlaceStore
{
    public async Task<IReadOnlyList<UnitPlace>> ListAsync(CancellationToken cancellationToken) =>
        await db.CompanyUnits.AsNoTracking()
            .Where(unit => unit.IsActive)
            .OrderBy(unit => unit.Name)
            .Select(unit => new UnitPlace(unit.Id, unit.TenantId, unit.Name, unit.CityCode, unit.Contact, unit.Address))
            .ToListAsync(cancellationToken);

    public async Task<bool> ChangeCityAsync(Guid companyId, Guid unitId, UnitCity city, CancellationToken cancellationToken)
    {
        var unit = await db.CompanyUnits.OfCompany(companyId).SingleOrDefaultAsync(item => item.Id == unitId, cancellationToken);
        if (unit is null) return false;
        (unit.CityCode, unit.Contact, unit.Address) = (city.CityCode, city.Contact, city.Address);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
