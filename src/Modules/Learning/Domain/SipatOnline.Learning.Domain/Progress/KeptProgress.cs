namespace SipatOnline.Learning.Domain.Progress;

/// <summary>How far someone was in a video when it was last kept.</summary>
public sealed record KeptProgress(
    long LastPlaybackPositionMilliseconds,
    DateTimeOffset FirstStartedAt,
    DateTimeOffset LastAccessedAt,
    DateTimeOffset? CompletedAt,
    IReadOnlyCollection<WatchedRange> WatchedRanges)
{
    /// <summary>Whether it can be of a video this long: the stretches are apart from each other, and nothing is before the start.</summary>
    public bool FitsIn(long durationMilliseconds)
    {
        var ranges = WatchedRanges.OrderBy(range => range.StartMilliseconds).ToArray();
        return LastPlaybackPositionMilliseconds >= 0 && LastPlaybackPositionMilliseconds <= durationMilliseconds &&
            ranges.All(range => range.FitsIn(durationMilliseconds)) &&
            ranges.Zip(ranges.Skip(1)).All(pair => pair.First.EndMilliseconds < pair.Second.StartMilliseconds) &&
            LastAccessedAt >= FirstStartedAt && (CompletedAt is null || CompletedAt >= FirstStartedAt);
    }
}
