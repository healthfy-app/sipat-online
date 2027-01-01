using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Platform;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Identity.Infrastructure.Platform;

public sealed class EfPlatformEmployeeQueries(PlatformDbContext dbContext, IPeopleProgress progress) : IPlatformEmployeeQueries
{
    public async Task<PlatformCompanyEmployeePage?> PageAsync(PlatformEmployeeSearch query, CancellationToken cancellationToken)
    {
        var (tenantId, page, order) = (query.TenantId, query.Page, query.Order);
        var company = await dbContext.Tenants.Companies().AsNoTracking()
            .Where(tenant => tenant.Id == tenantId)
            .Select(tenant => new { tenant.Id, tenant.Key, tenant.Name })
            .SingleOrDefaultAsync(cancellationToken);
        if (company is null) return null;

        var people = Found(query);
        var totalCount = await people.CountAsync(cancellationToken);
        // progress and level are not columns of the person: for their order everyone found is read, and the page is cut after
        var rows = await RowsAsync(people, tenantId, order, order.IsCounted ? null : page, cancellationToken);
        var ids = rows.Select(person => person.Id).ToArray();
        var levels = await CompanyLevels.OfAsync(dbContext, tenantId, ids, cancellationToken);
        // a page without anyone asks no one's progress
        var lessons = ids.Length == 0
            ? new Dictionary<Guid, LessonTally>()
            : await progress.LessonsAsync(tenantId, ids, cancellationToken);

        var items = rows
            .Select(person => Summary(person, lessons.GetValueOrDefault(person.Id) ?? LessonTally.None, levels.GetValueOrDefault(person.Id)));
        if (order.IsCounted) items = Counted(items, order).Skip(page.Offset).Take(page.Limit);
        return new PlatformCompanyEmployeePage(company.Id, company.Key, company.Name, page.Of(items.ToArray(), totalCount));
    }

    /// <summary>Who the filter lets through, in no order yet.</summary>
    private IQueryable<PlatformIdentityUser> Found(PlatformEmployeeSearch query)
    {
        var (tenantId, scope, search, includeInactive, _, _) = query;
        return dbContext.People(tenantId).AsNoTracking()
            .Where(user => includeInactive || user.IsActive)
            .Within(scope).Named(search);
    }

    /// <summary>The people in the order asked, by name inside it; the whole list when no page is given.</summary>
    private Task<List<CompanyEmployeeRow>> RowsAsync(
        IQueryable<PlatformIdentityUser> people, Guid tenantId, PlatformEmployeeOrder order, PageRequest? page, CancellationToken cancellationToken)
    {
        var units = dbContext.CompanyUnits.OfCompany(tenantId);
        var sectors = dbContext.CompanySectors.OfCompany(tenantId);
        var down = order.Descending;
        var first = order.Column switch
        {
            PlatformEmployeeColumn.Name => people.By(user => user.DisplayName, down),
            PlatformEmployeeColumn.Login => people.By(user => user.EmployeeIdentifier, down),
            PlatformEmployeeColumn.Status => people.By(user => user.IsActive, down),
            // the sector goes the same way as its unit
            PlatformEmployeeColumn.Unit when down => people
                .OrderByDescending(user => units.Where(unit => unit.Id == user.UnitId).Select(unit => unit.Name).FirstOrDefault())
                .ThenByDescending(user => sectors.Where(sector => sector.Id == user.SectorId).Select(sector => sector.Name).FirstOrDefault()),
            PlatformEmployeeColumn.Unit => people
                .OrderBy(user => units.Where(unit => unit.Id == user.UnitId).Select(unit => unit.Name).FirstOrDefault())
                .ThenBy(user => sectors.Where(sector => sector.Id == user.SectorId).Select(sector => sector.Name).FirstOrDefault()),
            _ => people.OrderBy(user => user.DisplayName),
        };
        IQueryable<PlatformIdentityUser> ordered = first
            .ThenBy(user => user.DisplayName)
            .ThenBy(user => user.EmployeeIdentifier)
            .ThenBy(user => user.Id);
        if (page is not null) ordered = ordered.Skip(page.Offset).Take(page.Limit);
        return ordered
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

    /// <summary>The people, already by name, by what was counted for each: the sort keeps the names in order inside a draw.</summary>
    private static IEnumerable<PlatformCompanyEmployeeSummary> Counted(IEnumerable<PlatformCompanyEmployeeSummary> people, PlatformEmployeeOrder order)
    {
        Func<PlatformCompanyEmployeeSummary, int> key = order.Column == PlatformEmployeeColumn.Level
            ? person => (int)person.Level
            : person => person.ProgressPercentage;
        return order.Descending ? people.OrderByDescending(key) : people.OrderBy(key);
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
