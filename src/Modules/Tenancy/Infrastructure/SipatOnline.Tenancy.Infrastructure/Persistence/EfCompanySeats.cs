using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Contracts;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>The places of a company, counted over its people. What the limit is and how its refusal reads is <see cref="CompanyPeopleLimit"/>.</summary>
public sealed class EfCompanySeats(PlatformDbContext db) : ICompanySeats
{
    public Task<int> TakenAsync(Guid companyId, CancellationToken cancellationToken) =>
        db.People(companyId).CountAsync(user => user.IsActive, cancellationToken);

    public async Task<FreeSeats?> FreeAsync(Guid companyId, bool told, CancellationToken cancellationToken) =>
        await LimitAsync(companyId, cancellationToken) is { } limit
            ? new FreeSeats(CompanyPeopleLimit.Room(limit, await TakenAsync(companyId, cancellationToken)), CompanyPeopleLimit.Message(limit, 0, told))
            : null;

    public async Task<DomainError?> RefusalAsync(Guid companyId, int adding, bool told, CancellationToken cancellationToken)
    {
        if (adding <= 0) return null;
        // a company without a limit does not wait in line
        if (!await db.Tenants.AnyAsync(item => item.Id == companyId && item.MaxPeople != null, cancellationToken)) return null;
        await db.Database.ExecuteSqlInterpolatedAsync($"""SELECT 1 FROM tenancy."Tenants" WHERE "Id" = {companyId} FOR UPDATE""", cancellationToken);
        return await LimitAsync(companyId, cancellationToken) is { } limit
            ? CompanyPeopleLimit.Refusal(limit, await TakenAsync(companyId, cancellationToken), adding, told)
            : null;
    }

    private Task<int?> LimitAsync(Guid companyId, CancellationToken cancellationToken) =>
        db.Tenants.AsNoTracking().Where(item => item.Id == companyId).Select(item => item.MaxPeople).SingleOrDefaultAsync(cancellationToken);
}
