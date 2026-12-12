using SipatOnline.Engagement.Domain.Comments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Chat;

namespace SipatOnline.Infrastructure.Comments;

/// <summary>
/// Someone liked a video of a training. Like the comments, it belongs to the video inside the training, not to the
/// lesson: a day published again keeps its likes. There is no dislike: a like taken back is simply gone, with what was
/// written on it.
/// </summary>
public sealed class VideoLikeEntity
{
    public Guid TenantId { get; set; }

    public Guid SipatEventId { get; set; }

    /// <summary>The video, as its lessons name it (see <c>LessonReference</c>).</summary>
    public string VideoReference { get; set; } = string.Empty;

    public Guid UserId { get; set; }

    public DateTimeOffset LikedAt { get; set; }

    /// <summary>
    /// The comment of the like: what the person wrote in the small box that comes after liking. It is not one of the
    /// comments under the video: nobody of the company reads it, only the person and the operation.
    /// </summary>
    public string? Comment { get; set; }

    public DateTimeOffset? CommentedAt { get; set; }
}

public sealed class VideoLikeEntityConfiguration : IEntityTypeConfiguration<VideoLikeEntity>
{
    public void Configure(EntityTypeBuilder<VideoLikeEntity> builder)
    {
        builder.ToTable("VideoLikes", "comments");
        // the likes of a video in a company are counted by the start of the key; a second tap is the same row
        builder.HasKey(like => new { like.TenantId, like.SipatEventId, like.VideoReference, like.UserId });
        builder.Property(like => like.VideoReference).HasMaxLength(256).IsRequired();
        builder.Property(like => like.Comment).HasMaxLength(CommentLimits.MaximumLength);
        // what one person liked, for the marks on their list of videos
        builder.HasIndex(like => new { like.TenantId, like.UserId });
    }
}
