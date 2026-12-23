namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>The likes of one video in one company.</summary>
/// <param name="Ever">All the time, whatever the period; the other numbers are of the period.</param>
/// <param name="Feedbacks">The likes that came with words.</param>
/// <param name="LastLikedAt">Null when nobody of the company liked it in the period.</param>
public sealed record VideoLikeCount(string Video, Guid CompanyId, int Ever, int Likes, int Feedbacks, DateTimeOffset? LastLikedAt);
