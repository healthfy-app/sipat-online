using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Infrastructure.Persistence.Engagement.Chat;

public sealed class ChatBlockedWordEntityConfiguration : IEntityTypeConfiguration<ChatBlockedWordEntity>
{
    public void Configure(EntityTypeBuilder<ChatBlockedWordEntity> builder)
    {
        builder.ToTable("BlockedWords", "chat");
        builder.HasKey(word => word.Id);
        builder.Property(word => word.Id).ValueGeneratedNever();
        builder.Property(word => word.Word).HasMaxLength(ChatLimits.WordLength).IsRequired();
        builder.Property(word => word.WordKey).HasMaxLength(ChatLimits.WordLength).IsRequired();
        builder.HasIndex(word => word.WordKey).IsUnique();
    }
}
