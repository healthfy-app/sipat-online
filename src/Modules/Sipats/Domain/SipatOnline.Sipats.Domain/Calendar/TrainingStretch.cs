using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Sipats.Domain.Calendar;

/// <summary>
/// When a training is on the calendar: from its first day to the last one it can be taken on, and the days of it that
/// have a date. The training keeps its start as the UTC midnight of its first day, and its end as the one after its last.
/// </summary>
public sealed record TrainingStretch
{
    /// <summary>What stands between the names of two days that share a date.</summary>
    private const string Between = " · ";

    private TrainingStretch(DateOnly first, DateOnly last, IReadOnlyList<CalendarDay> days)
    {
        First = first;
        Last = last;
        Days = days;
    }

    public DateOnly First { get; }

    /// <summary>The last day it can be taken: its last day, or its limit date when that is further ahead.</summary>
    public DateOnly Last { get; }

    /// <summary>The days it happens on, in order and one for each date; none when no day of it has a date.</summary>
    public IReadOnlyList<CalendarDay> Days { get; }

    /// <summary>
    /// The days the training is held on: its dated days or, when none has a date, its first one. On the others it is only
    /// open, for who has not done it yet.
    /// </summary>
    public IReadOnlyList<DateOnly> Held => Days.Count > 0 ? [.. Days.Select(day => day.Date)] : [First];

    /// <summary>
    /// From when the training starts to the day just before it ends. A day dated outside of that is not shown: the
    /// training's own dates are what every other screen says of it.
    /// </summary>
    public static TrainingStretch Of(DateTimeOffset startsAt, DateTimeOffset endsAt, IEnumerable<CalendarDay> days)
    {
        var first = DateOnly.FromDateTime(startsAt.UtcDateTime);
        var end = CompanyAccess.LastDay(endsAt);
        var last = end < first ? first : end;

        return new TrainingStretch(first, last, [.. days
            .Where(day => day.Date >= first && day.Date <= last)
            .GroupBy(day => day.Date)
            .OrderBy(sameDate => sameDate.Key)
            .Select(sameDate => new CalendarDay(sameDate.Key, string.Join(Between, sameDate.Select(day => day.Title))))]);
    }
}
