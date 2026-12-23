using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Application.Signup.Links;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Infrastructure.Signup;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Signup;
using SipatOnline.Tenancy.Contracts;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfSignupDeskQueries(PlatformDbContext db, ICompanySeats seats) : ISignupDeskQueries
{
    public async Task<SignupCompanyFace> CompanyAsync(Guid tenant, CancellationToken cancellationToken) =>
        await db.Tenants.AsNoTracking().Where(item => item.Id == tenant)
            .Select(item => new SignupCompanyFace(item.Key, item.PrimaryColor, item.MaxPeople)).SingleAsync(cancellationToken);

    public async Task<IReadOnlyList<SignupLinkRecord>> LinksAsync(Guid tenant, CancellationToken cancellationToken) =>
        (await db.SignupLinks.AsNoTracking().OfCompany(tenant).Where(item => !item.AtLogin).OrderByDescending(item => item.CreatedAt)
            .ToListAsync(cancellationToken)).Select(SignupLinkRows.ToRecord).ToArray();

    public async Task<IReadOnlyList<SignupLinkWaiting>> WaitingByLinkAsync(Guid tenant, PeopleScope scope, CancellationToken cancellationToken) =>
        await SignupRequestScope.Within(db.SignupRequests.AsNoTracking().OfCompany(tenant).Where(item => item.Status == SignupStatus.Pending), scope)
            .GroupBy(item => item.LinkId).Select(group => new SignupLinkWaiting(group.Key, group.Count())).ToListAsync(cancellationToken);

    public async Task<SignupLinkRecord> DoorAsync(Guid tenant, DateTimeOffset now, CancellationToken cancellationToken) =>
        SignupLinkRows.ToRecord(await SignupDoorRows.ReadAsync(db, tenant, now, cancellationToken));

    public async Task<SignupRosterCount> RosterCountAsync(Guid tenant, CancellationToken cancellationToken) =>
        new(await db.SignupRoster.CountAsync(item => item.TenantId == tenant, cancellationToken),
            await db.SignupRoster.CountAsync(item => item.TenantId == tenant && item.UserId != null, cancellationToken));

    public Task<int> PeopleAsync(Guid tenant, CancellationToken cancellationToken) => seats.TakenAsync(tenant, cancellationToken);

    public Task<int> WaitingAsync(Guid linkId, CancellationToken cancellationToken) =>
        db.SignupRequests.CountAsync(item => item.LinkId == linkId && item.Status == SignupStatus.Pending, cancellationToken);

    public Task<int?> MaxPeopleAsync(Guid tenant, CancellationToken cancellationToken) =>
        db.Tenants.Where(item => item.Id == tenant).Select(item => item.MaxPeople).SingleAsync(cancellationToken);
}
