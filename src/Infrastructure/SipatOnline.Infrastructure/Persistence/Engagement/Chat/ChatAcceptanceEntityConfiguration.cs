using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Engagement.Chat;

public sealed class ChatAcceptanceEntityConfiguration : IEntityTypeConfiguration<ChatAcceptanceEntity>
{
    public void Configure(EntityTypeBuilder<ChatAcceptanceEntity> builder)
    {
        builder.ToTable("Acceptances", "chat");
        builder.HasKey(acceptance => acceptance.UserId);
        builder.Property(acceptance => acceptance.UserId).ValueGeneratedNever();
        builder.HasIndex(acceptance => acceptance.TenantId);
    }
}
