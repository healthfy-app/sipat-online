namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>The like under a video: whether the person liked it, how many of the company did, and the person's comment of the like.</summary>
public sealed record VideoLike(bool Liked, int Count, string? Comment);
