using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Engagement.Chat;

public sealed class ChatMessageEntityConfiguration : IEntityTypeConfiguration<ChatMessageEntity>
{
    public void Configure(EntityTypeBuilder<ChatMessageEntity> builder)
    {
        builder.ToTable("Messages", "chat");
        builder.HasKey(message => message.Id);
        builder.Property(message => message.Id).UseIdentityByDefaultColumn();
        builder.Property(message => message.Body).HasMaxLength(2000).IsRequired();
        builder.Property(message => message.RemovalReason).HasMaxLength(200);
        builder.Property(message => message.PreservedReason).HasMaxLength(200);
        builder.HasIndex(message => new { message.TenantId, message.UnitId, message.Id });
        // an open chat asks every few seconds what was removed lately: only the few removed or hidden messages are indexed
        builder.HasIndex(message => new { message.TenantId, message.UnitId }, "IX_Messages_Removed")
            .HasFilter("\"RemovedAt\" IS NOT NULL OR \"HiddenAt\" IS NOT NULL");
        builder.HasIndex(message => message.SentAt);
        builder.HasIndex(message => message.AuthorId);
    }
}
