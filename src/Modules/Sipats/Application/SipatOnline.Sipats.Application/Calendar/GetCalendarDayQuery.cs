using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>The day asked of the calendar, with who is in training on it.</summary>
public sealed record GetCalendarDayQuery(DateOnly Day, CalendarChoice Choice);
