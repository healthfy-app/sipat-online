using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfSignupRequestQueries(PlatformDbContext db) : ISignupRequestQueries
{
    public Task<SignupRequestFacts?> RequestAsync(TenantId tenant, string receiptHash, CancellationToken cancellationToken) =>
        db.SignupRequests.AsNoTracking().OfCompany(tenant.Value).Where(item => item.ReceiptHash == receiptHash)
            .Select(item => new SignupRequestFacts(item.Status, item.UserId, item.Login, item.Name, item.UnitId, item.SectorId))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<SignupAccountFacts?> ActiveAccountAsync(Guid? userId, CancellationToken cancellationToken) =>
        db.Users.AsNoTracking().Where(user => user.Id == userId && user.IsActive)
            .Select(user => new SignupAccountFacts(user.EmployeeIdentifier, user.DisplayName, user.UnitId, user.SectorId))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<(string? Unit, string? Sector)> PlaceNamesAsync(Guid? unitId, Guid? sectorId, CancellationToken cancellationToken) =>
        (unitId is null ? null : await db.CompanyUnits.AsNoTracking().Where(item => item.Id == unitId).Select(item => item.Name).SingleOrDefaultAsync(cancellationToken),
            sectorId is null ? null : await db.CompanySectors.AsNoTracking().Where(item => item.Id == sectorId).Select(item => item.Name).SingleOrDefaultAsync(cancellationToken));
}
