namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>A comment under a video, or an answer to one (<paramref name="ParentId"/>), with how many likes it got.</summary>
public sealed record SaidComment(long Id, long? ParentId, string Video, Guid CompanyId, Guid AuthorId, bool FromOperation, string Body, DateTimeOffset SentAt, int Likes);
