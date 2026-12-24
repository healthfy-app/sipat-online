using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Domain.Comments.Likes;

/// <summary>The days a report of the likes is about: the last ones until today, whole days of Brasília, or all the time.</summary>
/// <param name="Days">How many days; null for all the time.</param>
/// <param name="ChartDays">How many days the chart shows: the ones of the period, or the last ones of all the time.</param>
public sealed record VideoLikePeriod(int? Days, int ChartDays, DateOnly Today)
{
    /// <summary>The days asked for, when they are a period. What is not one (none, zero, more than the longest) is all the time, never an error.</summary>
    /// <param name="longest">The longest period there is, in days.</param>
    /// <param name="chart">The days of the chart of all the time.</param>
    public static VideoLikePeriod Of(int? asked, int longest, int chart, DateOnly today)
    {
        int? days = asked is > 0 && asked <= longest ? asked : null;
        return new VideoLikePeriod(days, days ?? chart, today);
    }

    /// <summary>The first moment of the period; null for all the time.</summary>
    public DateTimeOffset? Since => Days is { } days ? StartOf(days) : null;

    /// <summary>The first moment of the period before it, of the same length; null for all the time.</summary>
    public DateTimeOffset? Before => Days is { } days ? StartOf(2 * days) : null;

    /// <summary>The first moment of the chart.</summary>
    public DateTimeOffset ChartSince => StartOf(ChartDays);

    /// <summary>Every day of the chart, the oldest first.</summary>
    public IEnumerable<DateOnly> Chart => Enumerable.Range(1 - ChartDays, ChartDays).Select(Today.AddDays);

    private DateTimeOffset StartOf(int days) => Brasilia.StartOf(Today.AddDays(1 - days));
}
