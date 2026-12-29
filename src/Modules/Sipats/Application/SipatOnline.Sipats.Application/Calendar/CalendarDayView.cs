using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>A day of the calendar and the companies in training on it, by name.</summary>
public sealed record CalendarDayView(DateOnly Day, IReadOnlyList<CalendarCompanyRow> Companies, DayInTraining InTraining);
