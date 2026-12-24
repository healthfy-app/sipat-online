namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>Words about a video, as the operation reads them: a comment under the video or the feedback of a like.</summary>
public sealed record VideoLikeWords(string Author, string Company, string Body, DateTimeOffset SentAt, string? Video = null, int Likes = 0);
