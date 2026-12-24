using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Infrastructure.Persistence.Engagement.Chat;

public sealed class ChatExportEntityConfiguration : IEntityTypeConfiguration<ChatExportEntity>
{
    public void Configure(EntityTypeBuilder<ChatExportEntity> builder)
    {
        builder.ToTable("Exports", "chat");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.RequestedBy).HasMaxLength(ChatLimits.RequesterMaximum).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(ChatLimits.ExportReasonMaximum).IsRequired();
        builder.Property(item => item.Sha256).HasMaxLength(64).IsRequired();
        builder.HasIndex(item => new { item.TenantId, item.ExportedAt });
    }
}
