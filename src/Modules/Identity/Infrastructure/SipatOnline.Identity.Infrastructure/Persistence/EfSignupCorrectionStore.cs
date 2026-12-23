using Microsoft.EntityFrameworkCore;
using Npgsql;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup.Desk;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Infrastructure.Signup;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity.Signup;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfSignupCorrectionStore(PlatformDbContext db) : ISignupCorrectionStore
{
    private SignupRequestEntity? found;

    public async Task<SignupDeskRequest?> FindPendingAsync(TenantId tenant, PeopleScope scope, Guid requestId, CancellationToken cancellationToken)
    {
        found = await SignupRequestScope.Pending(db, tenant, scope).SingleOrDefaultAsync(item => item.Id == requestId, cancellationToken);
        return found is null ? null : SignupRequestRows.ToDesk(found);
    }

    public Task<bool> UnitIsActiveAsync(TenantId tenant, Guid unitId, CancellationToken cancellationToken) =>
        db.CompanyUnits.OfCompany(tenant.Value).AnyAsync(item => item.Id == unitId && item.IsActive, cancellationToken);

    public Task<bool> SectorAllowedAsync(TenantId tenant, Guid? unitId, Guid sectorId, bool wholeCompany, CancellationToken cancellationToken) =>
        db.CompanySectors.OfCompany(tenant.Value).AnyAsync(item => item.Id == sectorId && item.IsActive &&
            (wholeCompany || db.CompanyUnitSectors.Any(link => link.UnitId == unitId && link.SectorId == sectorId)), cancellationToken);

    public async Task<bool> RegistrationTakenAsync(TenantId tenant, Guid exceptRequestId, string normalizedLogin, string registration, CancellationToken cancellationToken) =>
        await db.Users.OfCompany(tenant.Value).AnyAsync(user => user.NormalizedEmployeeIdentifier == normalizedLogin || user.RegistrationNumber == registration, cancellationToken) ||
        await db.SignupRequests.OfCompany(tenant.Value).AnyAsync(item => item.Id != exceptRequestId && item.Status == SignupStatus.Pending && item.NormalizedLogin == normalizedLogin,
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
