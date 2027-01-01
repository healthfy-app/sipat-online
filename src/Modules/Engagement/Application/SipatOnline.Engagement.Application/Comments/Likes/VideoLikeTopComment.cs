namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>A comment (or an answer, <paramref name="Answer"/>) among the most liked, with the video it is under.</summary>
public sealed record VideoLikeTopComment(long Id, string Author, string Company, string Body, DateTimeOffset SentAt, int Likes, bool Answer, string Video,
    string? Picture, string? Frame);
