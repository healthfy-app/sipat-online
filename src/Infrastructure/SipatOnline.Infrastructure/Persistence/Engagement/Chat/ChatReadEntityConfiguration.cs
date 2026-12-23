using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SipatOnline.Infrastructure.Persistence.Engagement.Chat;

public sealed class ChatReadEntityConfiguration : IEntityTypeConfiguration<ChatReadEntity>
{
    public void Configure(EntityTypeBuilder<ChatReadEntity> builder)
    {
        builder.ToTable("Reads", "chat");
        builder.HasKey(read => new { read.UserId, read.TenantId, read.GroupId });
    }
}
