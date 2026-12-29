using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>The year asked of the calendar, in numbers.</summary>
public sealed record GetCalendarYearQuery(int Year, CalendarChoice Choice);
