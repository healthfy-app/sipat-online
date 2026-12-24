namespace SipatOnline.Learning.Domain.Quality;

/// <summary>What the database adds up for a group of sessions. Percentages are worked out from these, never stored.</summary>
public sealed record QualityTotals(
    int Sessions,
    int NeverStarted,
    int StalledSessions,
    long StallMilliseconds,
    long WatchedMilliseconds,
    double? AverageStartupMilliseconds)
{
    /// <summary>Nothing was played.</summary>
    public static QualityTotals None { get; } = new(0, 0, 0, 0, 0, null);

    /// <summary>The time spent in front of the video, watching it or waiting for it.</summary>
    public long PlayedMilliseconds => WatchedMilliseconds + StallMilliseconds;

    /// <summary>How much of that time was spent waiting, from 0 to 1.</summary>
    public double StalledShare => PlayedMilliseconds > 0 ? (double)StallMilliseconds / PlayedMilliseconds : 0;
}
