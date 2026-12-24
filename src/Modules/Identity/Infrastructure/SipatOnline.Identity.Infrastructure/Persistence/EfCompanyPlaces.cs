using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Registry;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfCompanyPlaces(PlatformDbContext db) : ICompanyPlaces
{
    public Task<bool> UnitListedAsync(TenantId tenantId, Guid unitId, CancellationToken cancellationToken) =>
        db.CompanyUnits.OfCompany(tenantId.Value).AnyAsync(item => item.Id == unitId && item.IsActive, cancellationToken);

    public Task<bool> SectorOfferedAsync(
        TenantId tenantId,
        IReadOnlyCollection<Guid>? units,
        Guid sectorId,
        CancellationToken cancellationToken)
    {
        var sectors = db.CompanySectors.OfCompany(tenantId.Value).Where(item => item.Id == sectorId && item.IsActive);
        if (units is null) return sectors.AnyAsync(cancellationToken);
        var links = db.CompanyUnitSectors.OfCompany(tenantId.Value).Where(link => units.Contains(link.UnitId));
        return sectors.AnyAsync(item => links.Any(link => link.SectorId == item.Id), cancellationToken);
    }
}
