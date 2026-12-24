namespace SipatOnline.Learning.Domain.Progress;

public readonly record struct WatchedRange(long StartMilliseconds, long EndMilliseconds)
{
    public long LengthMilliseconds => EndMilliseconds - StartMilliseconds;

    /// <summary>Whether it is a stretch of a video this long: it has a length, and both ends are inside.</summary>
    public bool FitsIn(long durationMilliseconds) =>
        StartMilliseconds >= 0 && EndMilliseconds > StartMilliseconds && EndMilliseconds <= durationMilliseconds;

    /// <summary>The stretches watched with one more, ordered and never overlapping: two that touch are one.</summary>
    public static IReadOnlyList<WatchedRange> Merge(IEnumerable<WatchedRange> watched, WatchedRange added)
    {
        var merged = new List<WatchedRange>();
        foreach (var range in watched.Append(added).OrderBy(range => range.StartMilliseconds))
        {
            if (merged.Count == 0 || merged[^1].EndMilliseconds < range.StartMilliseconds) merged.Add(range);
            else merged[^1] = merged[^1] with { EndMilliseconds = Math.Max(merged[^1].EndMilliseconds, range.EndMilliseconds) };
        }

        return merged;
    }
}
