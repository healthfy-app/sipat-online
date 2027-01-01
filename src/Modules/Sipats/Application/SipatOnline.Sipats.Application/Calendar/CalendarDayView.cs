using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>A day of the calendar, the companies in training on it and the ones that only have a training open, by name.</summary>
public sealed record CalendarDayView(DateOnly Day, IReadOnlyList<CalendarCompanyRow> Companies, IReadOnlyList<CalendarCompanyRow> OnlyOpen, DayInTraining InTraining);
