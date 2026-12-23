using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Engagement.Chat;

public sealed class ChatMuteEntityConfiguration : IEntityTypeConfiguration<ChatMuteEntity>
{
    public void Configure(EntityTypeBuilder<ChatMuteEntity> builder)
    {
        builder.ToTable("Mutes", "chat");
        builder.HasKey(mute => new { mute.TenantId, mute.UserId });
        builder.Property(mute => mute.Reason).HasMaxLength(200);
    }
}
