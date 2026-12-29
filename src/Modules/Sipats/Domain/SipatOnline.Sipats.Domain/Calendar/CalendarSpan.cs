using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Sipats.Domain.Calendar;

/// <summary>
/// The months a calendar is asked for: whole ones, counted from the first day of a month. There is a most at a time, so
/// that a page showing a year has room on both sides of it and nobody reads every training there ever was.
/// </summary>
public sealed record CalendarSpan
{
    public const int StandardMonths = 3;
    public const int MaximumMonths = 24;
    public const int FirstYear = 2020;
    public const int LastYear = 2100;

    private CalendarSpan(DateOnly from, int months)
    {
        From = from;
        Months = months;
    }

    /// <summary>The first day of the first month.</summary>
    public DateOnly From { get; }

    public int Months { get; }

    /// <summary>The last day of the last month.</summary>
    public DateOnly To => From.AddMonths(Months).AddDays(-1);

    /// <summary>
    /// The months from the one <paramref name="from"/> is in. With no day asked for they start at this month, and with no
    /// count they are the standard ones.
    /// </summary>
    public static Result<CalendarSpan> Of(DateOnly? from, int? months, DateOnly today)
    {
        var count = months ?? StandardMonths;
        if (count is < 1 or > MaximumMonths) return CalendarSpanErrors.MonthsInvalid;

        var day = from ?? today;
        if (day.Year is < FirstYear or > LastYear) return CalendarSpanErrors.FromInvalid;

        return Result<CalendarSpan>.Success(new CalendarSpan(new DateOnly(day.Year, day.Month, 1), count));
    }

    /// <summary>The twelve months of a year.</summary>
    public static Result<CalendarSpan> OfYear(int year) =>
        year is < FirstYear or > LastYear
            ? CalendarSpanErrors.FromInvalid
            : Result<CalendarSpan>.Success(new CalendarSpan(new DateOnly(year, 1, 1), 12));

    /// <summary>Whether what goes from <paramref name="first"/> to <paramref name="last"/>, both included, has a day in these months.</summary>
    public bool Touches(DateOnly first, DateOnly last) => first <= To && last >= From;
}
