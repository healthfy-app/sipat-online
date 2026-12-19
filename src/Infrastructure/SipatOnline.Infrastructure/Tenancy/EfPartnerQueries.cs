using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Sipats.Domain.Sipats;
using SipatOnline.Tenancy.Application.Partners;

namespace SipatOnline.Infrastructure.Tenancy;

/// <summary>
/// The panel of a partner. Its request is at the partner's address, so the company filter would show the partner's own
/// rows: the trainings of its companies are read across companies, kept to the companies linked to it.
/// </summary>
public sealed class EfPartnerQueries(PlatformDbContext db) : IPartnerQueries
{
    public Task<string?> NameAsync(Guid partnerId, CancellationToken cancellationToken) =>
        db.Tenants.Partners().AsNoTracking().Where(tenant => tenant.Id == partnerId).Select(tenant => tenant.Name)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<PartnerOverview>> ListAsync(CancellationToken cancellationToken)
    {
        var participant = PlatformRoles.Participant.ToUpperInvariant();
        var manager = PlatformRoles.PartnerManager.ToUpperInvariant();
        var partners = await db.Tenants.Partners().AsNoTracking()
            .OrderBy(partner => partner.Name).ThenBy(partner => partner.Id)
            .Select(partner => new PartnerOverview(partner.Id, partner.Key, partner.Name, partner.Cnpj, partner.LogoReference, partner.IsActive,
                db.Tenants.Count(company => company.PartnerId == partner.Id),
                db.Users.Count(user => user.IsActive && db.Tenants.Any(company => company.Id == user.TenantId && company.PartnerId == partner.Id) &&
                    db.UserRoles.Any(link => link.UserId == user.Id &&
                        db.Roles.Any(role => role.Id == link.RoleId && role.NormalizedName == participant))),
                db.Users.Count(user => user.TenantId == partner.Id && user.IsActive &&
                    db.UserRoles.Any(link => link.UserId == user.Id &&
                        db.Roles.Any(role => role.Id == link.RoleId && role.NormalizedName == manager))),
                partner.CreatedAt, partner.AwaitingApproval, partner.Contact))
            .ToListAsync(cancellationToken);

        // who asked on the site and waits: the operation reads who asked and the e-mail they enter with, to decide
        var waiting = partners.Where(partner => partner.AwaitingApproval).Select(partner => (Guid?)partner.Id).ToArray();
        if (waiting.Length == 0) return partners;
        var asked = (await db.Users.AsNoTracking().Where(user => waiting.Contains(user.TenantId))
                .OrderBy(user => user.CreatedAt).Select(user => new { user.TenantId, user.DisplayName, user.EmployeeIdentifier })
                .ToListAsync(cancellationToken))
            .GroupBy(user => user.TenantId!.Value).ToDictionary(group => group.Key, group => group.First());
        return [.. partners.Select(partner => asked.TryGetValue(partner.Id, out var first)
            ? partner with { ManagerName = first.DisplayName, ManagerLogin = first.EmployeeIdentifier }
            : partner)];
    }

    public async Task<IReadOnlyList<PartnerCompanyCard>> CompaniesAsync(Guid partnerId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var participant = PlatformRoles.Participant.ToUpperInvariant();
        var companies = await db.Tenants.Companies().AsNoTracking()
            .Where(tenant => tenant.PartnerId == partnerId)
            .Select(tenant => new
            {
                tenant.Id,
                tenant.Key,
                tenant.Name,
                tenant.LogoReference,
                tenant.Plan,
                tenant.MaxPeople,
                tenant.IsActive,
                tenant.IsDemo,
                People = db.Users.Count(user => user.TenantId == tenant.Id && user.IsActive &&
                    db.UserRoles.Any(link => link.UserId == user.Id &&
                        db.Roles.Any(role => role.Id == link.RoleId && role.NormalizedName == participant)))
            })
            .OrderBy(company => company.Name).ThenBy(company => company.Id)
            .ToListAsync(cancellationToken);

        var ids = companies.Select(company => company.Id).ToArray();
        var trainings = (await db.SipatEvents.AsNoTracking().AcrossCompanies()
                .Where(item => ids.Contains(item.TenantId) && item.Status == SipatEventStatus.Published && item.StartsAt <= now)
                .Select(item => new { item.TenantId, item.Title, item.StartsAt, item.EndsAt })
                .ToListAsync(cancellationToken))
            .GroupBy(item => item.TenantId)
            .ToDictionary(group => group.Key, group =>
                group.Where(item => item.EndsAt >= now).OrderBy(item => item.EndsAt).FirstOrDefault()
                ?? group.OrderByDescending(item => item.EndsAt).First());

        return companies.Select(company =>
        {
            var training = trainings.GetValueOrDefault(company.Id);
            return new PartnerCompanyCard(company.Id, company.Key, company.Name, company.LogoReference,
                Enum.IsDefined(typeof(CompanyPlan), company.Plan) ? ((CompanyPlan)company.Plan).ToString() : nameof(CompanyPlan.Bronze),
                company.People, company.MaxPeople, training?.Title, training?.StartsAt, training?.EndsAt, company.IsActive, company.IsDemo);
        }).ToArray();
    }
}
