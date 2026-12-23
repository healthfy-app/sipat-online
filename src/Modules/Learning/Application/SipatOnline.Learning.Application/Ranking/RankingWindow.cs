namespace SipatOnline.Learning.Application.Ranking;

/// <summary>What is shown of a long list in order.</summary>
public static class RankingWindow
{
    /// <summary>The first ones and, when the one asked for is further down, that one with its two neighbours.</summary>
    public static IReadOnlyList<T> Around<T>(IReadOnlyList<T> ordered, int? position, int first)
    {
        if (position is not { } place || place <= first) return [.. ordered.Take(first)];
        var from = Math.Max(first, place - 2);
        return [.. ordered.Take(first), .. ordered.Skip(from).Take(place - from + 1)];
    }
}
