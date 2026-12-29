using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Sipats.Endpoints.Calendar;

/// <summary>A day of a training on the calendar: its date and the name it was given.</summary>
public sealed record CalendarDayResponse(DateOnly Date, string Title)
{
    public static CalendarDayResponse Of(CalendarDay day) => new(day.Date, day.Title);
}
