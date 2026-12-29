using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Sipats.Endpoints.Calendar;

/// <summary>A day of the calendar and how many companies are in training on it.</summary>
public sealed record CalendarDayCountResponse(DateOnly Date, int Companies)
{
    public static CalendarDayCountResponse Of(DayCount day) => new(day.Date, day.Companies);
}
