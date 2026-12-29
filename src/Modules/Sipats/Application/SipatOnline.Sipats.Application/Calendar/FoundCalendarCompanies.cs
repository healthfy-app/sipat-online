namespace SipatOnline.Sipats.Application.Calendar;

/// <summary>The first companies a search found, by name, and how many it found in all.</summary>
public sealed record FoundCalendarCompanies(IReadOnlyList<CalendarCompanyRow> Companies, int Total)
{
    public static FoundCalendarCompanies None { get; } = new([], 0);
}
