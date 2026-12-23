using SipatOnline.Learning.Application.Quality;

namespace SipatOnline.Learning.Infrastructure.Quality;

/// <summary>The sums of a group of sessions, in the shape the query writes them.</summary>
internal sealed class SessionTotals
{
    public int Sessions { get; set; }

    public int NeverStarted { get; set; }

    public int StalledSessions { get; set; }

    public long StallMilliseconds { get; set; }

    public long WatchedMilliseconds { get; set; }

    public double? AverageStartupMilliseconds { get; set; }

    public QualityTotals ToTotals() =>
        new(Sessions, NeverStarted, StalledSessions, StallMilliseconds, WatchedMilliseconds, AverageStartupMilliseconds);
}
