using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Engagement.Comments;

public sealed class CommentLikeEntityConfiguration : IEntityTypeConfiguration<CommentLikeEntity>
{
    public void Configure(EntityTypeBuilder<CommentLikeEntity> builder)
    {
        builder.ToTable("CommentLikes", "comments");
        // the likes of a comment are counted by the start of the key; a second tap is the same row
        builder.HasKey(like => new { like.CommentId, like.UserId });
        builder.HasIndex(like => new { like.TenantId, like.LikedAt });
        builder.HasIndex(like => like.UserId);
        // a comment that leaves (removed by time, or with its training) takes its likes
        builder.HasOne<VideoCommentEntity>().WithMany().HasForeignKey(like => like.CommentId).OnDelete(DeleteBehavior.Cascade);
    }
}
