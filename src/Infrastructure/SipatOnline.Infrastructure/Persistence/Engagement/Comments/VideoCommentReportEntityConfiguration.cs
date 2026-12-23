using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Engagement.Comments;

public sealed class VideoCommentReportEntityConfiguration : IEntityTypeConfiguration<VideoCommentReportEntity>
{
    public void Configure(EntityTypeBuilder<VideoCommentReportEntity> builder)
    {
        builder.ToTable("CommentReports", "comments");
        builder.HasKey(report => report.Id);
        builder.Property(report => report.Id).ValueGeneratedNever();
        builder.Property(report => report.Category).HasMaxLength(20).IsRequired();
        builder.HasIndex(report => new { report.CommentId, report.ReporterId }).IsUnique();
        builder.HasIndex(report => new { report.TenantId, report.ResolvedAt });
        builder.HasOne<VideoCommentEntity>().WithMany().HasForeignKey(report => report.CommentId).OnDelete(DeleteBehavior.Cascade);
    }
}
