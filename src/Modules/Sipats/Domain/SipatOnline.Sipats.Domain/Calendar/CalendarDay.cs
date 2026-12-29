namespace SipatOnline.Sipats.Domain.Calendar;

/// <summary>A day of a training that has a date: the date, and the name the day was given.</summary>
public sealed record CalendarDay(DateOnly Date, string Title);
