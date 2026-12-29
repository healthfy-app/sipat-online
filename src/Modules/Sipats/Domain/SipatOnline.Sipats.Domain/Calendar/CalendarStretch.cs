namespace SipatOnline.Sipats.Domain.Calendar;

/// <summary>Some days in a row on the calendar, from the first to the last, both of them included.</summary>
public sealed record CalendarStretch(DateOnly First, DateOnly Last);
