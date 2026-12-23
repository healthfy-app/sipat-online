using Microsoft.EntityFrameworkCore;
using Npgsql;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Application.Signup.Desk;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Infrastructure.Signup;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Signup;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfSignupCorrectionStore(PlatformDbContext db) : ISignupCorrectionStore
{
    private SignupRequestEntity? found;

    public async Task<SignupDeskRequest?> FindPendingAsync(Guid tenant, PeopleScope scope, Guid requestId, CancellationToken cancellationToken)
    {
        found = await SignupRequestScope.Pending(db, tenant, scope).SingleOrDefaultAsync(item => item.Id == requestId, cancellationToken);
        return found is null ? null : SignupRequestRows.ToDesk(found);
    }

    public Task<bool> UnitIsActiveAsync(Guid tenant, Guid unitId, CancellationToken cancellationToken) =>
        db.CompanyUnits.AnyAsync(item => item.Id == unitId && item.TenantId == tenant && item.IsActive, cancellationToken);

    public Task<bool> SectorAllowedAsync(Guid tenant, Guid? unitId, Guid sectorId, bool wholeCompany, CancellationToken cancellationToken) =>
        db.CompanySectors.AnyAsync(item => item.Id == sectorId && item.TenantId == tenant && item.IsActive &&
            (wholeCompany || db.CompanyUnitSectors.Any(link => link.UnitId == unitId && link.SectorId == sectorId)), cancellationToken);

    public async Task<bool> RegistrationTakenAsync(Guid tenant, Guid exceptRequestId, string normalizedLogin, string registration, CancellationToken cancellationToken) =>
        await db.Users.AnyAsync(user => user.TenantId == tenant && (user.NormalizedEmployeeIdentifier == normalizedLogin || user.RegistrationNumber == registration), cancellationToken) ||
        await db.SignupRequests.AnyAsync(item => item.TenantId == tenant && item.Id != exceptRequestId && item.Status == SignupStatus.Pending && item.NormalizedLogin == normalizedLogin,
            cancellationToken);

    public async Task<bool> SaveAsync(SignupDeskRequest request, CancellationToken cancellationToken)
    {
        SignupRequestRows.Correct(request, found!);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }
}
