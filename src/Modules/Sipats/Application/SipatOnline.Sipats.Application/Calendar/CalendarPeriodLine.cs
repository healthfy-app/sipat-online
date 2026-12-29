using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>A company and the time it is on the calendar: one line of the month.</summary>
public sealed record CalendarPeriodLine(CalendarCompanyRow Company, CompanyPeriod Period);
