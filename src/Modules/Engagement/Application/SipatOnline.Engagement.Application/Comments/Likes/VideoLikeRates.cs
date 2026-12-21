namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>
/// How much a video is liked: the likes over the people who saw it (who watched it, or more, who liked it), and the
/// videos that call for attention, the least liked among those enough people watched.
/// </summary>
public static class VideoLikeRates
{
    /// <summary>Fewer people than this watching says too little about a video.</summary>
    public const int AttentionMinimumViewers = 5;

    public const int AttentionCount = 5;

    /// <summary>The people who saw a video: who watched it or, when more, who liked it.</summary>
    public static int Viewers(string reference, IReadOnlyDictionary<string, int> watched, IReadOnlyDictionary<string, int> liked) =>
        Math.Max(watched.GetValueOrDefault(reference), liked.GetValueOrDefault(reference));

    /// <summary>The share, in percent, of who saw the video that liked it.</summary>
    public static int RateOf(string reference, IReadOnlyDictionary<string, int> watched, IReadOnlyDictionary<string, int> liked)
    {
        var viewers = Viewers(reference, watched, liked);
        return viewers == 0 ? 0 : (int)Math.Round(liked.GetValueOrDefault(reference) * 100.0 / viewers);
    }

    /// <summary>The same share over every video together.</summary>
    public static int Overall(IReadOnlyDictionary<string, int> watched, IReadOnlyDictionary<string, int> liked)
    {
        var people = watched.Keys.Concat(liked.Keys).Distinct().Sum(reference => Viewers(reference, watched, liked));
        return people == 0 ? 0 : (int)Math.Round(liked.Values.Sum() * 100.0 / people);
    }

    /// <summary>The videos enough people watched, the least liked first (the most watched first among equals).</summary>
    public static (string Reference, int Viewers, int Rate)[] Attention(IReadOnlyDictionary<string, int> watched, IReadOnlyDictionary<string, int> liked) =>
        watched.Where(item => item.Value >= AttentionMinimumViewers)
            .Select(item => (Reference: item.Key, Viewers: item.Value, Rate: RateOf(item.Key, watched, liked)))
            .OrderBy(item => item.Rate).ThenByDescending(item => item.Viewers).Take(AttentionCount).ToArray();
}
