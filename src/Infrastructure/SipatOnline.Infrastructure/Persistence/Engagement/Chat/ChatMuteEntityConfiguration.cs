using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Infrastructure.Persistence.Engagement.Chat;

public sealed class ChatMuteEntityConfiguration : IEntityTypeConfiguration<ChatMuteEntity>
{
    public void Configure(EntityTypeBuilder<ChatMuteEntity> builder)
    {
        builder.ToTable("Mutes", "chat");
        builder.HasKey(mute => new { mute.TenantId, mute.UserId });
        builder.Property(mute => mute.Reason).HasMaxLength(ChatLimits.MuteReasonLength);
    }
}
