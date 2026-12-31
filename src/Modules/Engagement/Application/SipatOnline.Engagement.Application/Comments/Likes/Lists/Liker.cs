using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments.Likes;

namespace SipatOnline.Engagement.Application.Comments.Likes.Lists;

/// <summary>Someone who liked something: how many videos, how many with words, and the last time.</summary>
public sealed record Liker(Guid PersonId, string? Person, string? Login, Guid CompanyId, string? Company, int Likes, int Feedbacks, DateTimeOffset LikedAt)
{
    public static ColumnOrder<LikerColumn> Most { get; } = new(LikerColumn.Likes, true);
}
