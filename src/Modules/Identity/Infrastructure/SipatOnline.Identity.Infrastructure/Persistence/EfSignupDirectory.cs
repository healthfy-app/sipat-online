using Microsoft.EntityFrameworkCore;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Infrastructure;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfSignupDirectory(PlatformDbContext db) : ISignupDirectory
{
    public Task<string> CompanyNameAsync(Guid tenant, CancellationToken cancellationToken) =>
        db.Tenants.AsNoTracking().Where(item => item.Id == tenant).Select(item => item.Name).SingleAsync(cancellationToken);

    public async Task<IReadOnlyList<SignupUnit>> UnitsAsync(Guid tenant, Guid? onlyUnit, CancellationToken cancellationToken)
    {
        var units = await db.CompanyUnits.AsNoTracking().OfCompany(tenant).Where(item => item.IsActive && (onlyUnit == null || item.Id == onlyUnit))
            .OrderBy(item => item.Name).Select(item => new { item.Id, item.Name }).ToListAsync(cancellationToken);
        if (units.Count == 0) return [];
        var sectors = await (from pair in db.CompanyUnitSectors.AsNoTracking()
                             join sector in db.CompanySectors.AsNoTracking() on pair.SectorId equals sector.Id
                             where pair.TenantId == tenant && sector.IsActive
                             orderby sector.Name
                             select new { pair.UnitId, sector.Id, sector.Name }).ToListAsync(cancellationToken);
        var byUnit = sectors.ToLookup(item => item.UnitId, item => new SignupPlace(item.Id, item.Name));
        return units.Select(unit => new SignupUnit(unit.Id, unit.Name, byUnit[unit.Id].ToArray())).ToArray();
    }

    public Task<SignupPlace?> SectorAsync(Guid sectorId, CancellationToken cancellationToken) =>
        db.CompanySectors.AsNoTracking().Where(item => item.Id == sectorId).Select(item => new SignupPlace(item.Id, item.Name)).SingleOrDefaultAsync(cancellationToken);

    public async Task<SignupRosterLine?> RosterLineAsync(Guid tenant, string registration, CancellationToken cancellationToken) =>
        await db.SignupRoster.AsNoTracking().SingleOrDefaultAsync(item => item.TenantId == tenant && item.RegistrationNumber == registration, cancellationToken)
            is { } line ? new SignupRosterLine(line.Id, line.Name, line.UnitId, line.SectorId, line.UserId) : null;

    public Task<bool> HasRosterAsync(Guid tenant, CancellationToken cancellationToken) =>
        db.SignupRoster.AnyAsync(item => item.TenantId == tenant, cancellationToken);

    public async Task<IReadOnlyList<string>> OwnerNamesAsync(Guid tenant, string normalizedLogin, string registration, CancellationToken cancellationToken) =>
        await db.Users.AsNoTracking()
            .OfCompany(tenant).Where(user => (user.NormalizedEmployeeIdentifier == normalizedLogin || user.RegistrationNumber == registration))
            .Select(user => user.DisplayName).ToListAsync(cancellationToken);

    public Task<bool> IsWaitingAsync(Guid tenant, string normalizedLogin, string registration, CancellationToken cancellationToken) =>
        db.SignupRequests.AnyAsync(item => item.TenantId == tenant && item.Status == SignupStatus.Pending &&
            (item.NormalizedLogin == normalizedLogin || item.RegistrationNumber == registration), cancellationToken);

    public Task<string?> WaitingPasswordHashAsync(Guid tenant, string normalizedLogin, CancellationToken cancellationToken) =>
        db.SignupRequests.AsNoTracking()
            .OfCompany(tenant).Where(item => item.Status == SignupStatus.Pending && item.NormalizedLogin == normalizedLogin)
            .Select(item => item.PasswordHash).SingleOrDefaultAsync(cancellationToken);
}
