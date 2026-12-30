using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Sipats;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Sipats.Application.Calendar;
using SipatOnline.Sipats.Domain.Calendar;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Infrastructure.Persistence;

/// <summary>
/// The calendar's reading. It is asked by the operation on its own address, where the company filter lets every company
/// through; the companies and the days are of other modules, read here and never kept.
/// </summary>
public sealed class EfSipatCalendarQueries(PlatformDbContext db) : ISipatCalendarQueries
{
    private static readonly Expression<Func<TenantEntity, CalendarCompanyRow>> AsRow =
        company => new CalendarCompanyRow(company.Id, company.Name, company.LogoReference, company.IsDemo, company.AccessUntil);

    public Task<SipatCalendarRows> ReadAsync(CalendarSpan span, CancellationToken cancellationToken)
    {
        var (first, start, after) = (span.From, MidnightOf(span.From), MidnightOf(span.To.AddDays(1)));
        // of a company still open when the months start, all of them: which one is its last is not for the database to say
        return ReadAsync(
            from training in Kept
            join company in Companies on training.TenantId equals company.Id
            where (training.StartsAt < after && training.EndsAt > start) || company.AccessUntil >= first
            select training,
            cancellationToken);
    }

    public Task<SipatCalendarRows> ReadBetweenAsync(DateOnly first, DateOnly last, CancellationToken cancellationToken)
    {
        var (start, after) = (MidnightOf(first), MidnightOf(last.AddDays(1)));
        return ReadAsync(
            from training in Kept
            join company in Companies on training.TenantId equals company.Id
            where training.StartsAt < after && training.EndsAt > start
            select training,
            cancellationToken);
    }

    public Task<SipatCalendarRows> ReadCompanyAsync(Guid companyId, CancellationToken cancellationToken) =>
        ReadAsync(
            from training in Kept
            join company in Companies.Where(company => company.Id == companyId) on training.TenantId equals company.Id
            select training,
            cancellationToken);

    public async Task<IReadOnlyList<CalendarCompanyRow>> ListCompaniesAsync(bool withDrafts, CancellationToken cancellationToken)
    {
        var owners = (withDrafts ? Kept : Kept.Where(training => training.Status == SipatEventStatus.Published)).Select(training => training.TenantId);
        return await Companies
            .Where(company => owners.Contains(company.Id))
            .OrderBy(company => company.Name).ThenBy(company => company.Id)
            .Select(AsRow)
            .ToListAsync(cancellationToken);
    }

    /// <summary>The trainings that were not called off.</summary>
    private IQueryable<SipatEventEntity> Kept => db.SipatEvents.AsNoTracking().Where(training => training.Status != SipatEventStatus.Cancelled);

    /// <summary>The companies that are on.</summary>
    private IQueryable<TenantEntity> Companies => db.Tenants.AsNoTracking().Companies().Where(company => company.IsActive);

    /// <summary>The trainings asked for, of companies that are on, with their companies and their dated days.</summary>
    private async Task<SipatCalendarRows> ReadAsync(IQueryable<SipatEventEntity> trainings, CancellationToken cancellationToken)
    {
        var found = await trainings
            .Select(training => new { training.Id, training.TenantId, training.Title, training.Status, training.StartsAt, training.EndsAt, training.CourseId })
            .ToListAsync(cancellationToken);
        var owners = found.Select(training => training.TenantId).Distinct().ToArray();
        var companies = await Companies
            .Where(company => owners.Contains(company.Id))
            .OrderBy(company => company.Name).ThenBy(company => company.Id)
            .Select(AsRow)
            .ToListAsync(cancellationToken);

        var contents = found.Select(training => training.CourseId).Distinct().ToArray();
        var dated = await db.PlatformCourseLessons.AsNoTracking()
            .Where(day => contents.Contains(day.CourseId) && day.Date != null)
            .OrderBy(day => day.Position)
            .Select(day => new { day.CourseId, Date = day.Date!.Value, day.Title })
            .ToListAsync(cancellationToken);
        var daysOf = dated.ToLookup(day => day.CourseId, day => new CalendarDay(day.Date, day.Title));

        return new SipatCalendarRows(companies, [.. found
            .Select(training => new CalendarTrainingRow(training.Id, training.TenantId, training.Title, training.Status, training.StartsAt, training.EndsAt, [.. daysOf[training.CourseId]]))]);
    }

    /// <summary>A training keeps a day as its UTC midnight.</summary>
    private static DateTimeOffset MidnightOf(DateOnly day) => new(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
}
