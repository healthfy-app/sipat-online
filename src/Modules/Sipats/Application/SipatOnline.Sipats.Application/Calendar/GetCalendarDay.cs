using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>Who is in training on a day: the companies behind the number the calendar shows on it.</summary>
public sealed class GetCalendarDay(ICurrentActor actor, ITenantContext tenantContext, ISipatCalendarQueries calendar)
    : IUseCase<GetCalendarDayQuery, CalendarDayView>
{
    public async Task<Result<CalendarDayView>> HandleAsync(GetCalendarDayQuery query, CancellationToken cancellationToken)
    {
        // inside a company the filter would show only that company's: the calendar is of all of them, or of nobody
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return SipatCalendarErrors.Forbidden;

        // a day the calendar has no month for is refused as the month would be
        var span = CalendarSpan.Of(query.Day, 1, query.Day);
        if (!span.IsSuccess) return span.Error;

        // only the trainings the day is of: the others of its month, and of the companies still open, say nothing of it
        var (trainings, rows) = await calendar.ReadHeldAsync(query.Day, query.Day, query.Choice, cancellationToken);
        var day = DayInTraining.Of(query.Day, trainings);
        return Result<CalendarDayView>.Success(new CalendarDayView(query.Day, rows.CompaniesOf(day.Held), rows.CompaniesOf(day.OnlyOpen), day));
    }
}
