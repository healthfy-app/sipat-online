namespace SipatOnline.Infrastructure.Persistence.Engagement.Chat;

/// <summary>The person read the chat's notice (who sees the messages, for how long) and confirmed it.</summary>
public sealed class ChatAcceptanceEntity
{
    public Guid UserId { get; set; }

    public Guid TenantId { get; set; }

    public int Version { get; set; }

    public DateTimeOffset AcceptedAt { get; set; }
}
