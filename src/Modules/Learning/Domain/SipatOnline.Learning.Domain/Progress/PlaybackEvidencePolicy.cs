namespace SipatOnline.Learning.Domain.Progress;

/// <summary>
/// Decides whether a watched range reported by the browser is plausible for a playback session.
/// </summary>
public static class PlaybackEvidencePolicy
{
    /// <summary>
    /// Returns null when the range is refused; otherwise the accepted ranges merged (ordered, non-overlapping).
    /// </summary>
    public static IReadOnlyList<WatchedRange>? Accept(
        IReadOnlyList<WatchedRange> accepted,
        long startMilliseconds,
        long endMilliseconds,
        long durationMilliseconds,
        DateTimeOffset startedAt,
        DateTimeOffset expiresAt,
        DateTimeOffset now)
    {
        var reported = new WatchedRange(startMilliseconds, endMilliseconds);
        if (now > expiresAt || !reported.FitsIn(durationMilliseconds))
        {
            return null;
        }

        var ranges = WatchedRange.Merge(accepted, reported);
        var coveredMilliseconds = ranges.Sum(range => range.LengthMilliseconds);
        var maximumCoveredMilliseconds = (long)Math.Max(
            0,
            (now - startedAt).TotalMilliseconds * 2 + 2000);

        return coveredMilliseconds > maximumCoveredMilliseconds ? null : ranges;
    }
}
