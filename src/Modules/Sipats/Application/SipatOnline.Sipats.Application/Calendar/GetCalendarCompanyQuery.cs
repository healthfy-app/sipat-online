using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>The company asked of the calendar, with every training it has that the calendar is showing.</summary>
public sealed record GetCalendarCompanyQuery(Guid CompanyId, CalendarChoice Choice);
