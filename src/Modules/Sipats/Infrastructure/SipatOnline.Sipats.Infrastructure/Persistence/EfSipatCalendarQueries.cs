using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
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
    public async Task<SipatCalendarRows> ReadAsync(CalendarSpan span, CancellationToken cancellationToken)
    {
        var (first, start, after) = (span.From, MidnightOf(span.From), MidnightOf(span.To.AddDays(1)));
        var found = await (
            from training in db.SipatEvents.AsNoTracking()
            join company in db.Tenants.AsNoTracking().Companies() on training.TenantId equals company.Id
            where company.IsActive && training.Status != SipatEventStatus.Cancelled
                // of a company still open when the months start, all of them: which one is its last is not for the database to say
                && ((training.StartsAt < after && training.EndsAt > start) || company.AccessUntil >= first)
            orderby company.Name, company.Id
            select new
            {
                training.Id,
                training.Title,
                training.Status,
                training.StartsAt,
                training.EndsAt,
                training.CourseId,
                Company = new CalendarCompanyRow(
                    company.Id,
                    company.Name,
                    company.PrimaryColor,
                    company.LogoReference,
                    company.IsDemo,
                    company.AccessUntil,
                    db.Tenants.Count(earlier => earlier.CreatedAt < company.CreatedAt)),
            }).ToListAsync(cancellationToken);

        var contents = found.Select(row => row.CourseId).Distinct().ToArray();
        var dated = await db.PlatformCourseLessons.AsNoTracking()
            .Where(day => contents.Contains(day.CourseId) && day.Date != null)
            .OrderBy(day => day.Position)
            .Select(day => new { day.CourseId, Date = day.Date!.Value, day.Title })
            .ToListAsync(cancellationToken);
        var daysOf = dated.ToLookup(day => day.CourseId, day => new CalendarDay(day.Date, day.Title));

        return new SipatCalendarRows(
            [.. found.Select(row => row.Company).DistinctBy(company => company.Id)],
            [.. found.Select(row => new CalendarTrainingRow(row.Id, row.Company.Id, row.Title, row.Status, row.StartsAt, row.EndsAt, [.. daysOf[row.CourseId]]))]);
    }

    /// <summary>A training keeps a day as its UTC midnight.</summary>
    private static DateTimeOffset MidnightOf(DateOnly day) => new(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
}
