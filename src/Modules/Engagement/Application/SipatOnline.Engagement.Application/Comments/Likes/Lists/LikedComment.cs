using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments.Likes;

namespace SipatOnline.Engagement.Application.Comments.Likes.Lists;

/// <summary>A comment under a video, or an answer to one, with the likes it got in the period.</summary>
/// <param name="Author">Null when the operation wrote it (<paramref name="FromOperation"/>) or when the account is gone.</param>
/// <param name="Title">The video's name, which who reads the comments does not know.</param>
public sealed record LikedComment(long Id, bool Answer, Guid AuthorId, string? Author, bool FromOperation, Guid CompanyId, string? Company, string Reference, string Body, DateTimeOffset SentAt,
    int Likes, string? Title = null)
{
    public static ColumnOrder<LikedCommentColumn> Latest { get; } = new(LikedCommentColumn.SentAt, true);
}
