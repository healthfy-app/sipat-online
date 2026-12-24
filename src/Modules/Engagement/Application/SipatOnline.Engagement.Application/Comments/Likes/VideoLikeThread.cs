namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>A comment under a video with every answer it got, the oldest answer first.</summary>
public sealed record VideoLikeThread(string Author, string Company, string Body, DateTimeOffset SentAt, IReadOnlyList<VideoLikeWords> Replies, int Likes = 0);
