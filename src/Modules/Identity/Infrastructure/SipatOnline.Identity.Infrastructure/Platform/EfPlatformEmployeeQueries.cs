using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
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
        var (tenantId, page) = (query.TenantId, query.Page);
        var company = await dbContext.Tenants.Companies().AsNoTracking()
            .Where(tenant => tenant.Id == tenantId)
            .Select(tenant => new { tenant.Id, tenant.Key, tenant.Name })
            .SingleOrDefaultAsync(cancellationToken);
        if (company is null) return null;

        var people = Found(query);
        var totalCount = await people.CountAsync(cancellationToken);
        var rows = await RowsAsync(people, tenantId, page, cancellationToken);
        var ids = rows.Select(person => person.Id).ToArray();
        var levels = await CompanyLevels.OfAsync(dbContext, tenantId, ids, cancellationToken);
        // a page without anyone asks no one's progress
        var lessons = ids.Length == 0
            ? new Dictionary<Guid, LessonTally>()
            : await progress.LessonsAsync(tenantId, ids, cancellationToken);

        var items = rows
            .Select(person => Summary(person, lessons.GetValueOrDefault(person.Id) ?? LessonTally.None, levels.GetValueOrDefault(person.Id)))
            .ToArray();
        return new PlatformCompanyEmployeePage(company.Id, company.Key, company.Name, page.Of(items, totalCount));
    }

    /// <summary>Who the filter lets through, in no order yet.</summary>
    private IQueryable<PlatformIdentityUser> Found(PlatformEmployeeSearch query)
    {
        var (tenantId, scope, search, includeInactive, _) = query;
        var people = dbContext.People(tenantId).AsNoTracking()
            .Where(user => includeInactive || user.IsActive)
            .Within(scope);
        if (string.IsNullOrWhiteSpace(search)) return people;

        var pattern = SearchPattern.Containing(search);
        return people.Where(user =>
            EF.Functions.ILike(user.DisplayName, pattern, SearchPattern.Escape) ||
            EF.Functions.ILike(user.EmployeeIdentifier, pattern, SearchPattern.Escape));
    }

    private Task<List<CompanyEmployeeRow>> RowsAsync(
        IQueryable<PlatformIdentityUser> people, Guid tenantId, PageRequest page, CancellationToken cancellationToken)
    {
        var units = dbContext.CompanyUnits.OfCompany(tenantId);
        var sectors = dbContext.CompanySectors.OfCompany(tenantId);
        return people
            .OrderBy(user => user.DisplayName)
            .ThenBy(user => user.EmployeeIdentifier)
            .ThenBy(user => user.Id)
            .Skip(page.Offset)
            .Take(page.Limit)
            .Select(user => new CompanyEmployeeRow(
                user.Id,
                user.EmployeeIdentifier,
                user.DisplayName,
                user.IsActive,
                units.Where(unit => unit.Id == user.UnitId).Select(unit => unit.Name).FirstOrDefault(),
                sectors.Where(sector => sector.Id == user.SectorId).Select(sector => sector.Name).FirstOrDefault(),
                user.UnitId))
            .ToListAsync(cancellationToken);
    }

    private static PlatformCompanyEmployeeSummary Summary(CompanyEmployeeRow person, LessonTally lessons, CompanyLevel level)
    {
        var (given, finished) = lessons;
        return new PlatformCompanyEmployeeSummary(
            person.Id,
            person.LoginIdentifier,
            person.DisplayName,
            person.IsActive,
            given == 0 ? 0 : finished * 100 / given,
            finished,
            given,
            person.UnitName,
            person.SectorName,
            level,
            person.UnitId);
    }
}
