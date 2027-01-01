using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments.Likes;

namespace SipatOnline.Engagement.Application.Comments.Likes.Lists;

/// <summary>One like: who gave it, to which video, when, and the words that came with it.</summary>
/// <param name="Person">Null when the account is gone; the like is still counted.</param>
/// <param name="Title">The video's name, which who reads the likes does not know.</param>
public sealed record GivenLike(Guid PersonId, string? Person, string? Login, Guid CompanyId, string? Company, string Reference, DateTimeOffset LikedAt, string? Words, string? Title = null)
{
    public static ColumnOrder<LikeColumn> Latest { get; } = new(LikeColumn.LikedAt, true);
}
