using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>
/// How many companies are in training on each day and in each month of a year. It answers with numbers alone, so the answer
/// is as small with a thousand companies as with five: who they are is asked a day at a time (<see cref="GetCalendarDay"/>).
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

        // only the trainings with a day in the year: a company that is just still open in it has no day to count
        var (trainings, rows) = await calendar.ReadHeldAsync(span.Value.From, span.Value.To, query.Choice, cancellationToken);
        return Result<CalendarYearView>.Success(new CalendarYearView(
            Brasilia.Today(clock),
            query.Year,
            rows.Companies.Any(company => company.IsDemo),
            CalendarCounts.Of(span.Value, trainings)));
    }
}
