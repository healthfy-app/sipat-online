namespace SipatOnline.Sipats.Domain.Calendar;

/// <summary>How many companies have a training held in a month, which is named by its first day.</summary>
public sealed record MonthCount(DateOnly Month, int Companies);
