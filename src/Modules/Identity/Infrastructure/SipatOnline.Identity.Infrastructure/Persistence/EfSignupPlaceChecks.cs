using Microsoft.EntityFrameworkCore;
using SipatOnline.Identity.Application.Signup.Links;
using SipatOnline.Infrastructure;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfSignupPlaceChecks(PlatformDbContext db) : ISignupPlaceChecks
{
    public Task<bool> UnitIsActiveAsync(Guid tenant, Guid unitId, CancellationToken cancellationToken) =>
        db.CompanyUnits.AnyAsync(item => item.Id == unitId && item.TenantId == tenant && item.IsActive, cancellationToken);

    public Task<bool> SectorOfUnitAsync(Guid tenant, Guid unitId, Guid sectorId, CancellationToken cancellationToken) =>
        db.CompanyUnitSectors.AnyAsync(item => item.UnitId == unitId && item.SectorId == sectorId && item.TenantId == tenant, cancellationToken);
}
