using Microsoft.EntityFrameworkCore;
using SipatOnline.Identity.Application.Platform;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Identity.Infrastructure.Platform;

public sealed class EfPlatformEmployeeQueries(PlatformDbContext dbContext, IPeopleProgress progress) : IPlatformEmployeeQueries
{
    public async Task<PlatformCompanyEmployeePage?> PageAsync(PlatformEmployeeSearch query, CancellationToken cancellationToken)
    {
        var (tenantId, scope, search, includeInactive, offset, limit) = (query.TenantId, query.Scope, query.Search, query.IncludeInactive, query.Offset, query.Limit);
        var company = await dbContext.Tenants.Companies().AsNoTracking()
            .Where(tenant => tenant.Id == tenantId)
            .Select(tenant => new { tenant.Id, tenant.Key, tenant.Name })
            .SingleOrDefaultAsync(cancellationToken);
        if (company is null)
        {
            return null;
        }

        var usersQuery = dbContext.People(tenantId).AsNoTracking()
            .Where(user => includeInactive || user.IsActive)
            .Within(scope);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            usersQuery = usersQuery.Where(user =>
                user.DisplayName.ToLower().Contains(term) ||
                user.EmployeeIdentifier.ToLower().Contains(term));
        }

        var units = dbContext.CompanyUnits.OfCompany(tenantId);
        var sectors = dbContext.CompanySectors.OfCompany(tenantId);
        var totalCount = await usersQuery.CountAsync(cancellationToken);
        var users = await usersQuery
            .OrderBy(user => user.DisplayName)
            .ThenBy(user => user.EmployeeIdentifier)
            .ThenBy(user => user.Id)
            .Skip(offset)
            .Take(limit)
            .Select(user => new CompanyEmployeeRow(
                user.Id,
                user.EmployeeIdentifier,
                user.DisplayName,
                user.IsActive,
                units.Where(unit => unit.Id == user.UnitId).Select(unit => unit.Name).FirstOrDefault(),
                sectors.Where(sector => sector.Id == user.SectorId).Select(sector => sector.Name).FirstOrDefault(),
                user.UnitId))
            .ToListAsync(cancellationToken);

        var participantIds = users.Select(user => user.Id).ToArray();
        var levels = await CompanyLevels.OfAsync(dbContext, tenantId, participantIds, cancellationToken);
        if (participantIds.Length == 0)
        {
            return new PlatformCompanyEmployeePage(
                company.Id,
                company.Key,
                company.Name,
                [],
                offset,
                limit,
                totalCount);
        }

        var lessons = await progress.LessonsAsync(tenantId, participantIds, cancellationToken);

        var items = users.Select(user =>
        {
            var (given, finished) = lessons.GetValueOrDefault(user.Id) ?? LessonTally.None;
            return new PlatformCompanyEmployeeSummary(
                user.Id,
                user.LoginIdentifier,
                user.DisplayName,
                user.IsActive,
                given == 0 ? 0 : finished * 100 / given,
                finished,
                given,
                user.UnitName,
                user.SectorName,
                levels.GetValueOrDefault(user.Id),
                user.UnitId);
        }).ToArray();

        return new PlatformCompanyEmployeePage(
            company.Id,
            company.Key,
            company.Name,
            items,
            offset,
            limit,
            totalCount);
    }
}
