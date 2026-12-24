using SipatOnline.Engagement.Domain.Comments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Engagement.Comments;

public sealed class VideoCommentEntityConfiguration : IEntityTypeConfiguration<VideoCommentEntity>
{
    public void Configure(EntityTypeBuilder<VideoCommentEntity> builder)
    {
        builder.ToTable("Comments", "comments");
        builder.HasKey(comment => comment.Id);
        builder.Property(comment => comment.Id).UseIdentityByDefaultColumn();
        builder.Property(comment => comment.VideoReference).HasMaxLength(256).IsRequired();
        builder.Property(comment => comment.VideoTitle).HasMaxLength(200).IsRequired();
        builder.Property(comment => comment.Body).HasMaxLength(CommentLimits.MaximumLength).IsRequired();
        builder.Property(comment => comment.IsQuestion).HasComputedColumnSql(
            """
            "ParentId" IS NULL AND NOT "FromCompany" AND NOT "FromOperation" AND strpos("Body", '?') > 0
            """, stored: true);
        // the comments of a video, the newest first: what every participant who reaches the section asks
        builder.HasIndex(comment => new { comment.TenantId, comment.SipatEventId, comment.VideoReference, comment.Id })
            .HasFilter("\"ParentId\" IS NULL");
        // only the answers: counting the comments of a video never walks through every company's
        builder.HasIndex(comment => comment.ParentId).HasFilter("\"ParentId\" IS NOT NULL");
        builder.HasIndex(comment => new { comment.TenantId, comment.Id });
        // only the questions: what waits for an answer is counted and listed without walking through everything that was said
        builder.HasIndex(comment => new { comment.TenantId, comment.Id }, "IX_Comments_Questions").HasFilter("\"IsQuestion\"");
        builder.HasIndex(comment => comment.AuthorId);
        builder.HasIndex(comment => comment.SentAt);
        builder.HasOne<VideoCommentEntity>().WithMany().HasForeignKey(comment => comment.ParentId).OnDelete(DeleteBehavior.Cascade);
    }
}
