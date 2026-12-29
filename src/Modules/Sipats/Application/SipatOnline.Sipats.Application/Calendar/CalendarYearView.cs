using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>A year of the calendar in numbers.</summary>
/// <param name="Today">Brasília's: the page never does the calendar itself.</param>
/// <param name="HasDemos">Some company of the year is a demonstration, so there is something to show or hide.</param>
public sealed record CalendarYearView(DateOnly Today, int Year, bool HasDemos, CalendarCounts Counts);
