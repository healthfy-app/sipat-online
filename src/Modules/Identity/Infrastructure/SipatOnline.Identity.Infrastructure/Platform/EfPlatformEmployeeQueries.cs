using Microsoft.EntityFrameworkCore;
using SipatOnline.Identity.Application.Platform;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Tenancy;

namespace SipatOnline.Identity.Infrastructure.Platform;

public sealed class EfPlatformEmployeeQueries(PlatformDbContext dbContext, EmployeeLessonProgress lessonProgress) : IPlatformEmployeeQueries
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
                dbContext.CompanyUnits.Where(unit => unit.Id == user.UnitId && unit.TenantId == tenantId).Select(unit => unit.Name).FirstOrDefault(),
                dbContext.CompanySectors.Where(sector => sector.Id == user.SectorId && sector.TenantId == tenantId).Select(sector => sector.Name).FirstOrDefault(),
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

        var (totalsByParticipant, completedByParticipant) = await lessonProgress.OfAsync(tenantId, participantIds, cancellationToken);

        var items = users.Select(user =>
        {
            var lessonCount = totalsByParticipant.GetValueOrDefault(user.Id);
            var completedLessonCount = completedByParticipant.TryGetValue(user.Id, out var completedLessonIds)
                ? Math.Min(completedLessonIds.Count, lessonCount)
                : 0;
            return new PlatformCompanyEmployeeSummary(
                user.Id,
                user.LoginIdentifier,
                user.DisplayName,
                user.IsActive,
                lessonCount == 0 ? 0 : completedLessonCount * 100 / lessonCount,
                completedLessonCount,
                lessonCount,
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
