using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>
/// A year in numbers: how many companies are in training on each day and in each month of it, and how many are on its
/// calendar in all. It answers with numbers alone, so the answer is as small with a thousand companies as with five: who
/// they are is asked a day at a time (<see cref="GetCalendarDay"/>), or a page of a month (<see cref="GetCalendarPeriods"/>).
/// </summary>
public sealed class GetCalendarYear(ICurrentActor actor, ITenantContext tenantContext, ISipatCalendarQueries calendar, TimeProvider clock)
    : IUseCase<GetCalendarYearQuery, CalendarYearView>
{
    public async Task<Result<CalendarYearView>> HandleAsync(GetCalendarYearQuery query, CancellationToken cancellationToken)
    {
        // inside a company the filter would show only that company's: the calendar is of all of them, or of nobody
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return SipatCalendarErrors.Forbidden;

        var span = CalendarSpan.OfYear(query.Year);
        if (!span.IsSuccess) return span.Error;

        // everything on the calendar in the year, also of a company that is only still open in it: it has no day to
        // count, but it is one of the companies of the year, and a demonstration among them is there to show or hide
        var (trainings, rows) = await calendar.ReadShownAsync(span.Value, query.Choice, cancellationToken);
        return Result<CalendarYearView>.Success(new CalendarYearView(
            Brasilia.Today(clock),
            query.Year,
            rows.Companies.Any(company => company.IsDemo),
            CalendarCounts.Of(span.Value, trainings)));
    }
}
