using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments.Likes;

namespace SipatOnline.Engagement.Application.Comments.Likes.Lists;

/// <summary>Someone who liked a comment, and when.</summary>
public sealed record CommentLiker(Guid PersonId, string? Person, string? Login, Guid CompanyId, string? Company, DateTimeOffset LikedAt)
{
    public static ColumnOrder<LikeColumn> Latest { get; } = new(LikeColumn.LikedAt, true);
}
