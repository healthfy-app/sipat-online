using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Platform;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;

namespace SipatOnline.Identity.Infrastructure.Platform;

public sealed class EfUnitPlaceStore(PlatformDbContext db) : IUnitPlaceStore
{
    public async Task<IReadOnlyList<UnitPlace>> ListAsync(CancellationToken cancellationToken) =>
        await db.CompanyUnits.AsNoTracking()
            // the map shows the companies: a unit of a partner is on no list of it
            .Where(unit => unit.IsActive && db.Tenants.Companies().Any(company => company.Id == unit.TenantId))
            .OrderBy(unit => unit.Name)
            .Select(unit => new UnitPlace(unit.Id, unit.TenantId, unit.Name, unit.CityCode, unit.Contact, unit.Address))
            .ToListAsync(cancellationToken);

    public async Task<bool> ChangeCityAsync(TenantId company, Guid unitId, UnitCity city, CancellationToken cancellationToken) =>
        await db.CompanyUnits.OfCompany(company.Value).Where(item => item.Id == unitId).ExecuteUpdateAsync(set => set
            .SetProperty(unit => unit.CityCode, city.CityCode)
            .SetProperty(unit => unit.Contact, city.Contact)
            .SetProperty(unit => unit.Address, city.Address), cancellationToken) > 0;
}
