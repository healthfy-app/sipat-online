using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Infrastructure.Persistence.Engagement.Comments;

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
