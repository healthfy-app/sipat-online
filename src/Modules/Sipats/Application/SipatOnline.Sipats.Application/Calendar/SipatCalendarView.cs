using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>
/// The operation's calendar for some months: the trainings on it, in the order they start, and their companies, by name.
/// </summary>
/// <param name="Today">Brasília's: the page never does the calendar itself.</param>
public sealed record SipatCalendarView(DateOnly Today, CalendarSpan Span, IReadOnlyList<CalendarCompanyRow> Companies, IReadOnlyList<CalendarTraining> Trainings);
