using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Sipats.Domain.Calendar;

namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>A month of the calendar by company: a page of its lines, and how many companies the month has in all.</summary>
/// <param name="Today">Brasília's: the page never does the calendar itself.</param>
public sealed record CalendarPeriodsView(DateOnly Today, CalendarSpan Span, Page<CalendarPeriodLine> Lines);
