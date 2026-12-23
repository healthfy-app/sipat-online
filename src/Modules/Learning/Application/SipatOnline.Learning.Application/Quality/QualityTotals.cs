namespace SipatOnline.Learning.Application.Quality;

/// <summary>What the database adds up for a group of sessions. Percentages are worked out from these, never stored.</summary>
public sealed record QualityTotals(
    int Sessions,
    int NeverStarted,
    int StalledSessions,
    long StallMilliseconds,
    long WatchedMilliseconds,
    double? AverageStartupMilliseconds);
