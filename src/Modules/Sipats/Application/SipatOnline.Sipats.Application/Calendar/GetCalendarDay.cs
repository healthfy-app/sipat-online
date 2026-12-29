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

        var span = CalendarSpan.Of(query.Day, 1, query.Day);
        if (!span.IsSuccess) return span.Error;

        var (trainings, rows) = await calendar.ReadShownAsync(span.Value, query.Choice, cancellationToken);
        var day = DayInTraining.Of(query.Day, trainings);
        return Result<CalendarDayView>.Success(new CalendarDayView(query.Day, rows.CompaniesOf(day.Held), day));
    }
}
