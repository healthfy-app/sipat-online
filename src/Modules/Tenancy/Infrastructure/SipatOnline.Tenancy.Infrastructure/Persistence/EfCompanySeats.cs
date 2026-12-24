using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Contracts;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Tenancy.Application;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Contracts;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>The places of a company, counted over its people, in the transaction of who asks. What the limit is is <see cref="CompanyPeopleLimit"/>.</summary>
public sealed class EfCompanySeats(PlatformDbContext db, ICompanyPeople people) : ICompanySeats
{
    public async Task<int> TakenAsync(Guid companyId, CancellationToken cancellationToken) =>
        (await people.CountAsync([companyId], cancellationToken)).GetValueOrDefault(companyId)?.Participants ?? 0;

    public async Task<FreeSeats?> FreeAsync(Guid companyId, bool told, CancellationToken cancellationToken) =>
        await LimitAsync(companyId, cancellationToken) is { } limit
            ? new FreeSeats(CompanyPeopleLimit.Room(limit, await TakenAsync(companyId, cancellationToken)), TenancyErrors.PeopleLimitReached(limit, 0, told).Message)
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
