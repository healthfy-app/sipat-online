using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup.Links;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfSignupPlaceChecks(PlatformDbContext db) : ISignupPlaceChecks
{
    public Task<bool> UnitIsActiveAsync(TenantId tenant, Guid unitId, CancellationToken cancellationToken) =>
        db.CompanyUnits.OfCompany(tenant.Value).AnyAsync(item => item.Id == unitId && item.IsActive, cancellationToken);

    public Task<bool> SectorOfUnitAsync(TenantId tenant, Guid unitId, Guid sectorId, CancellationToken cancellationToken) =>
        db.CompanyUnitSectors.OfCompany(tenant.Value).AnyAsync(item => item.UnitId == unitId && item.SectorId == sectorId, cancellationToken);
}
