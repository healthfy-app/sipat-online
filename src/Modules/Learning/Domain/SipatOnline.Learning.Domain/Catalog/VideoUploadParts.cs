namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>How a video sent in parts is cut: a dropped connection costs at most one part.</summary>
public static class VideoUploadParts
{
    /// <summary>R2 wants every part but the last the same size and at least 5 MiB; 2 GB is 128 parts.</summary>
    public const long SizeBytes = 16L * 1024 * 1024;

    /// <summary>How many part links one call signs.</summary>
    public const int MaximumPerCall = 32;

    /// <summary>In how many parts a video of this size goes.</summary>
    public static int CountFor(long videoBytes) => (int)((videoBytes + SizeBytes - 1) / SizeBytes);

    /// <summary>The size of each part of a video of this size, in order: only the last one may be smaller.</summary>
    public static IEnumerable<long> SizesFor(long videoBytes) =>
        Enumerable.Range(0, CountFor(videoBytes)).Select(part => Math.Min(SizeBytes, videoBytes - part * SizeBytes));

    /// <summary>Whether these parts can be asked for in one call, each one a part a video inside the limit may have.</summary>
    public static bool CanSign(IReadOnlyList<int>? numbers) =>
        numbers is { Count: >= 1 and <= MaximumPerCall } &&
        numbers.All(number => number >= 1 && number <= CountFor(VideoUploadRules.MaximumSizeBytes));
}
