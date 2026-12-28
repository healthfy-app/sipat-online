using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>
/// The calendar of every company's trainings, for the operation on its own address: the days each one happens on, until
/// when it can be taken, and until when its company is open.
/// </summary>
public sealed class GetSipatCalendar(ICurrentActor actor, ITenantContext tenantContext, ISipatCalendarQueries calendar, TimeProvider clock)
    : IUseCase<GetSipatCalendarQuery, SipatCalendarView>
{
    public async Task<Result<SipatCalendarView>> HandleAsync(GetSipatCalendarQuery query, CancellationToken cancellationToken)
    {
        // inside a company the filter would show only that company's: the calendar is of all of them, or of nobody
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return SipatCalendarErrors.Forbidden;

        var today = Brasilia.Today(clock);
        var span = CalendarSpan.Of(query.From, query.Months, today);
        if (!span.IsSuccess) return span.Error;

        return Result<SipatCalendarView>.Success(SipatCalendarView.Of(today, span.Value, await calendar.ReadAsync(span.Value, cancellationToken)));
    }
}
