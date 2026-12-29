namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>The months asked of the calendar: from the one this day is in, and how many. Null is what the calendar opens with.</summary>
public sealed record GetSipatCalendarQuery(DateOnly? From, int? Months);
