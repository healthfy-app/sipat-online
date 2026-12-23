using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Platform;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Tenancy;

namespace SipatOnline.Identity.Infrastructure.Platform;

public sealed class EfPlatformCompanyQueries(PlatformDbContext dbContext) : IPlatformCompanyQueries
{
    public Task<bool> ExistsAsync(Guid companyId, CancellationToken cancellationToken) =>
        dbContext.Tenants.Companies().AnyAsync(tenant => tenant.Id == companyId, cancellationToken);

    public Task<PlatformCompanyReference?> FindAsync(Guid companyId, CancellationToken cancellationToken) =>
        dbContext.Tenants.Companies().AsNoTracking()
            .Where(tenant => tenant.Id == companyId)
            .Select(tenant => new PlatformCompanyReference(tenant.Id, tenant.Key, tenant.Name, tenant.IsActive))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<PlatformCompanyOverview>> ByEmployeeCountAsync(CancellationToken cancellationToken)
    {
        var participantRoleId = await dbContext.Roles.AsNoTracking()
            .Where(role => role.NormalizedName == PlatformRoles.Participant.ToUpperInvariant())
            .Select(role => (Guid?)role.Id)
            .SingleOrDefaultAsync(cancellationToken);
        var administratorRoleIds = await dbContext.Roles.AsNoTracking()
            .Where(role => role.NormalizedName == PlatformRoles.ClientAdmin.ToUpperInvariant())
            .Select(role => role.Id)
            .ToArrayAsync(cancellationToken);

        var companies = await dbContext.Tenants.Companies().AsNoTracking()
            .Select(tenant => new
            {
                tenant.Id,
                tenant.Key,
                tenant.Name,
                tenant.IsActive,
                tenant.CreatedAt,
                EmployeeCount = participantRoleId == null
                    ? 0
                    : dbContext.Users.Count(user =>
                        user.TenantId == tenant.Id &&
                        user.IsActive &&
                        dbContext.UserRoles.Any(userRole =>
                            userRole.UserId == user.Id &&
                            userRole.RoleId == participantRoleId)),
                AdministratorCount = dbContext.Users.Count(user =>
                    user.TenantId == tenant.Id &&
                    user.IsActive &&
                    dbContext.UserRoles.Any(userRole =>
                        userRole.UserId == user.Id &&
                        administratorRoleIds.Contains(userRole.RoleId))),
                TotalUserCount = dbContext.Users.Count(user => user.TenantId == tenant.Id),
                tenant.Plan,
                tenant.LogoReference,
                tenant.MaxPeople,
                tenant.Avatar3dDisabled,
                tenant.IsDemo,
                tenant.CityCode,
                tenant.Contact,
                tenant.Address,
                tenant.AccessUntil,
                // the renewals that reopened it and were not undone keep what the company had; the operation's reopenings are marked in the audit
                Renewals = dbContext.SiteOrders.Count(order => order.RenewsCompanyId == tenant.Id && order.PreviousPlan != null)
                    + dbContext.AuditEntries.Count(entry => entry.TenantId == tenant.Id && entry.Action == CompanyAccess.ChangedAction
                        && entry.Detail != null && entry.Detail.EndsWith(CompanyAccess.ReopeningMark)),
                // a door nobody used or changed is not in the table, and is open
                LoginSignup = !dbContext.SignupLinks.Any(link => link.TenantId == tenant.Id && link.AtLogin && !link.IsOpen),
                tenant.PartnerId,
                PartnerName = dbContext.Tenants.Where(partner => partner.Id == tenant.PartnerId).Select(partner => partner.Name).FirstOrDefault()
            })
            .OrderByDescending(company => company.EmployeeCount)
            .ThenBy(company => company.Name)
            .ThenBy(company => company.Id)
            .ToListAsync(cancellationToken);

        return companies.Select(company => new PlatformCompanyOverview(
            company.Id,
            company.Key,
            company.Name,
            company.IsActive,
            company.CreatedAt,
            company.EmployeeCount,
            company.AdministratorCount,
            company.TotalUserCount,
            Enum.IsDefined(typeof(CompanyPlan), company.Plan) ? ((CompanyPlan)company.Plan).ToString() : nameof(CompanyPlan.Bronze),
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
            company.Renewals)).ToArray();
    }
}
