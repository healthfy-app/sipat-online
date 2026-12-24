namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>A video of the report, with its likes in the period: how many, how many with words, the last one, and each company's.</summary>
internal sealed record LikedVideo(string Video, int Likes, int Feedbacks, DateTimeOffset LastLikedAt, IReadOnlyList<VideoLikeCount> Companies)
{
    /// <param name="counts">The likes of one video, company by company, only of the companies that liked it in the period.</param>
    public static LikedVideo Of(IGrouping<string, VideoLikeCount> counts) => new(counts.Key, counts.Sum(count => count.Likes), counts.Sum(count => count.Feedbacks),
        counts.Max(count => count.LastLikedAt) ?? default, [.. counts]);
}
