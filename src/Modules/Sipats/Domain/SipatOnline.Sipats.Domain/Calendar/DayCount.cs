namespace SipatOnline.Sipats.Domain.Calendar;

/// <summary>How many companies have a training held on a day.</summary>
public sealed record DayCount(DateOnly Date, int Companies);
