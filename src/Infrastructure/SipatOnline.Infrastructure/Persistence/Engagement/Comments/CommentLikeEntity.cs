namespace SipatOnline.Infrastructure.Persistence.Engagement.Comments;

/// <summary>Someone liked a comment under a video (or an answer). A like taken back is simply gone.</summary>
public sealed class CommentLikeEntity
{
    public long CommentId { get; set; }

    public Guid UserId { get; set; }

    public Guid TenantId { get; set; }

    public DateTimeOffset LikedAt { get; set; }
}
