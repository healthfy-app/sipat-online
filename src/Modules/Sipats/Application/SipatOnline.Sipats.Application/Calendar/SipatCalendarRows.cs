namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>What was read for the calendar: the trainings, and the companies they are of, by name.</summary>
public sealed record SipatCalendarRows(IReadOnlyList<CalendarCompanyRow> Companies, IReadOnlyList<CalendarTrainingRow> Trainings);
