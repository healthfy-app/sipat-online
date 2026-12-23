using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Engagement.Chat;

public sealed class ChatExportEntityConfiguration : IEntityTypeConfiguration<ChatExportEntity>
{
    public void Configure(EntityTypeBuilder<ChatExportEntity> builder)
    {
        builder.ToTable("Exports", "chat");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.RequestedBy).HasMaxLength(150).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(300).IsRequired();
        builder.Property(item => item.Sha256).HasMaxLength(64).IsRequired();
        builder.HasIndex(item => new { item.TenantId, item.ExportedAt });
    }
}
