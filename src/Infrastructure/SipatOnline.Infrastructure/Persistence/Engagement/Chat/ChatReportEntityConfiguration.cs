using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Engagement.Chat;

public sealed class ChatReportEntityConfiguration : IEntityTypeConfiguration<ChatReportEntity>
{
    public void Configure(EntityTypeBuilder<ChatReportEntity> builder)
    {
        builder.ToTable("Reports", "chat");
        builder.HasKey(report => report.Id);
        builder.Property(report => report.Id).ValueGeneratedNever();
        builder.Property(report => report.Reason).HasMaxLength(300);
        builder.Property(report => report.Category).HasMaxLength(20).IsRequired();
        builder.HasIndex(report => new { report.MessageId, report.ReporterId }).IsUnique();
        builder.HasIndex(report => new { report.TenantId, report.ResolvedAt });
        builder.HasOne<ChatMessageEntity>().WithMany().HasForeignKey(report => report.MessageId).OnDelete(DeleteBehavior.Cascade);
    }
}
