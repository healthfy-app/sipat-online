using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup.Links;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Signup.Links;
using SipatOnline.Identity.Infrastructure.Signup;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Tenancy.Contracts;

namespace SipatOnline.Identity.Infrastructure.Persistence;

public sealed class EfSignupDeskQueries(PlatformDbContext db, ICompanySeats seats, ICompanyLooks looks) : ISignupDeskQueries
{
    public async Task<SignupCompanyFace> CompanyAsync(TenantId tenant, CancellationToken cancellationToken)
    {
        var company = await db.Tenants.AsNoTracking().Where(item => item.Id == tenant.Value)
            .Select(item => new { item.Key, item.Name, item.MaxPeople }).SingleAsync(cancellationToken);
        var look = await looks.ShownAsync(tenant, cancellationToken);
        return new SignupCompanyFace(company.Key, company.Name, look.LogoReference, look.PrimaryColor, company.MaxPeople);
    }

    public async Task<IReadOnlyList<SignupLinkRecord>> LinksAsync(TenantId tenant, CancellationToken cancellationToken) =>
        (await db.SignupLinks.AsNoTracking().OfCompany(tenant.Value).Where(item => !item.AtLogin).OrderByDescending(item => item.CreatedAt)
            .ToListAsync(cancellationToken)).Select(SignupLinkRows.ToRecord).ToArray();

    public async Task<IReadOnlyList<SignupLinkWaiting>> WaitingByLinkAsync(TenantId tenant, PeopleScope scope, CancellationToken cancellationToken) =>
        await SignupRequestScope.Within(db.SignupRequests.AsNoTracking().OfCompany(tenant.Value).Where(item => item.Status == SignupStatus.Pending), scope)
            .GroupBy(item => item.LinkId).Select(group => new SignupLinkWaiting(group.Key, group.Count())).ToListAsync(cancellationToken);

    public async Task<SignupLinkRecord> DoorAsync(TenantId tenant, DateTimeOffset now, CancellationToken cancellationToken) =>
        SignupLinkRows.ToRecord(await SignupDoorRows.ReadAsync(db, tenant, now, cancellationToken));

    public async Task<SignupRosterCount> RosterCountAsync(TenantId tenant, CancellationToken cancellationToken) =>
        new(await db.SignupRoster.OfCompany(tenant.Value).CountAsync(cancellationToken),
            await db.SignupRoster.OfCompany(tenant.Value).CountAsync(item => item.UserId != null, cancellationToken));

    public Task<int> PeopleAsync(TenantId tenant, CancellationToken cancellationToken) => seats.TakenAsync(tenant.Value, cancellationToken);

    public Task<int> WaitingAsync(Guid linkId, CancellationToken cancellationToken) =>
        db.SignupRequests.CountAsync(item => item.LinkId == linkId && item.Status == SignupStatus.Pending, cancellationToken);

    public Task<int?> MaxPeopleAsync(TenantId tenant, CancellationToken cancellationToken) =>
        db.Tenants.Where(item => item.Id == tenant.Value).Select(item => item.MaxPeople).SingleAsync(cancellationToken);
}
