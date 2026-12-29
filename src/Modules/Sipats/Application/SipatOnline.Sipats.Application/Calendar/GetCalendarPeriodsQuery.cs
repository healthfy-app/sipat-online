using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>The month asked of the calendar, a company to a line: the one this day is in, the companies of a name, a page of them.</summary>
public sealed record GetCalendarPeriodsQuery(DateOnly Month, CalendarChoice Choice, string? Search, PageRequest Page);
