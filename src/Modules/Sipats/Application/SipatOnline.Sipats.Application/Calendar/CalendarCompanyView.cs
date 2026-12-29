using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>A company of the calendar and its trainings, in the order they start.</summary>
public sealed record CalendarCompanyView(CalendarCompanyRow Company, IReadOnlyList<CalendarTraining> Trainings);
