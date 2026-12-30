using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>What was typed to find a company on the calendar, and what the calendar is showing.</summary>
public sealed record FindCalendarCompaniesQuery(string? Search, CalendarChoice Choice);
