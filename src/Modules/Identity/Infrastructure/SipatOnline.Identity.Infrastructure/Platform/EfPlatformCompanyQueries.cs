using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Platform;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;

namespace SipatOnline.Identity.Infrastructure.Platform;

public sealed class EfPlatformCompanyQueries(PlatformDbContext dbContext) : IPlatformCompanyQueries
{
    public Task<bool> ExistsAsync(TenantId companyId, CancellationToken cancellationToken) =>
        One(companyId).AnyAsync(cancellationToken);

    public Task<PlatformCompanyReference?> FindAsync(TenantId companyId, CancellationToken cancellationToken) =>
        One(companyId).AsNoTracking()
            .Select(tenant => new PlatformCompanyReference(new TenantId(tenant.Id), tenant.Key, tenant.Name, tenant.IsActive))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<PlatformCompanyOverview?> OverviewAsync(TenantId companyId, CancellationToken cancellationToken) =>
        (await OverviewsAsync(One(companyId), companyId, cancellationToken)).SingleOrDefault();

    public async Task<IReadOnlyList<PlatformCompanyOverview>> ByEmployeeCountAsync(CancellationToken cancellationToken) =>
        // the order by name is kept among the ones with the same number of people
        [.. (await OverviewsAsync(dbContext.Tenants.Companies(), only: null, cancellationToken)).OrderByDescending(company => company.EmployeeCount)];

    private IQueryable<TenantEntity> One(TenantId companyId) => dbContext.Tenants.Companies().Where(tenant => tenant.Id == companyId.Value);

    /// <summary>
    /// Three questions, whatever the number of companies: the companies, their people and their renewals. The people and the
    /// renewals are counted for all of them at once, or for the only one asked, and a company that is in neither has none.
    /// </summary>
    private async Task<IEnumerable<PlatformCompanyOverview>> OverviewsAsync(IQueryable<TenantEntity> asked, TenantId? only, CancellationToken cancellationToken)
    {
        var companies = await asked.AsNoTracking()
            .OrderBy(tenant => tenant.Name).ThenBy(tenant => tenant.Id)
            .Select(tenant => new
            {
                tenant.Id,
                tenant.Key,
                tenant.Name,
                tenant.IsActive,
                tenant.CreatedAt,
                tenant.Plan,
                tenant.LogoReference,
                tenant.MaxPeople,
                tenant.Avatar3dDisabled,
                tenant.IsDemo,
                tenant.CityCode,
                tenant.Contact,
                tenant.Address,
                tenant.AccessUntil,
                // a door nobody used or changed is not in the table, and is open
                LoginSignup = !dbContext.SignupLinks.Any(link => link.TenantId == tenant.Id && link.AtLogin && !link.IsOpen),
                tenant.PartnerId,
                PartnerName = dbContext.Tenants.Where(partner => partner.Id == tenant.PartnerId).Select(partner => partner.Name).FirstOrDefault()
            })
            .ToListAsync(cancellationToken);
        var people = await PeopleAsync(only, cancellationToken);
        var renewals = await RenewalsAsync(only, cancellationToken);

        return companies
            .Select(company =>
            {
                var counted = people.GetValueOrDefault(company.Id);
                return new PlatformCompanyOverview(
                    company.Id,
                    company.Key,
                    company.Name,
                    company.IsActive,
                    company.CreatedAt,
                    counted.Employees,
                    counted.Administrators,
                    counted.All,
                    CompanyCapabilities.PlanOf(company.Plan).ToString(),
                    company.LogoReference,
                    company.MaxPeople,
                    !company.Avatar3dDisabled,
                    company.IsDemo,
                    company.CityCode,
                    company.Contact,
                    company.Address,
                    company.LoginSignup,
                    company.PartnerId,
                    company.PartnerName,
                    company.AccessUntil,
                    renewals.GetValueOrDefault(company.Id));
            });
    }

    /// <summary>The active participants, the active administrators and everybody, of each company that has anybody.</summary>
    private async Task<Dictionary<Guid, (int Employees, int Administrators, int All)>> PeopleAsync(TenantId? only, CancellationToken cancellationToken)
    {
        var (participant, administrator) = (PlatformRoles.Participant.ToUpperInvariant(), PlatformRoles.ClientAdmin.ToUpperInvariant());
        var roles = dbContext.UserRoles.Join(dbContext.Roles, of => of.RoleId, role => role.Id, (of, role) => new { of.UserId, role.NormalizedName });
        var people = dbContext.Users.AsNoTracking();
        if (only is { } company) people = people.OfCompany(company.Value);
        var counted = await people
            .Select(user => new
            {
                user.TenantId,
                IsEmployee = user.IsActive && roles.Any(role => role.UserId == user.Id && role.NormalizedName == participant),
                IsAdministrator = user.IsActive && roles.Any(role => role.UserId == user.Id && role.NormalizedName == administrator)
            })
            .GroupBy(user => user.TenantId)
            .Select(group => new
            {
                Company = group.Key,
                Employees = group.Count(user => user.IsEmployee),
                Administrators = group.Count(user => user.IsAdministrator),
                All = group.Count()
            })
            .ToListAsync(cancellationToken);
        // the operation's own people are of no company
        return counted.Where(row => row.Company is not null).ToDictionary(row => row.Company!.Value, row => (row.Employees, row.Administrators, row.All));
    }

    /// <summary>
    /// How many times each company was opened again: the renewals bought on the site that keep what the company had, so were
    /// not undone, and the times the operation opened a closed one.
    /// </summary>
    private async Task<Dictionary<Guid, int>> RenewalsAsync(TenantId? only, CancellationToken cancellationToken)
    {
        var bought = dbContext.SiteOrders.Where(order => order.PreviousPlan != null).Select(order => order.RenewsCompanyId);
        var reopened = dbContext.CompanyAccessChanges.Where(change => change.IsReopening).Select(change => (Guid?)change.TenantId);
        var times = bought.Concat(reopened);
        if (only?.Value is { } one) times = times.Where(company => company == one);
        var counted = await times.GroupBy(company => company)
            .Select(group => new { Company = group.Key, Times = group.Count() })
            .ToListAsync(cancellationToken);
        return counted.Where(row => row.Company is not null).ToDictionary(row => row.Company!.Value, row => row.Times);
    }
}
