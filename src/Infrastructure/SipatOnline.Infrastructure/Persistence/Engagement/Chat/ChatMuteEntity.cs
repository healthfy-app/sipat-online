namespace SipatOnline.Infrastructure.Persistence.Engagement.Chat;

/// <summary>A person who reads the chat but cannot write in it.</summary>
public sealed class ChatMuteEntity
{
    public Guid TenantId { get; set; }

    public Guid UserId { get; set; }

    public Guid MutedBy { get; set; }

    public DateTimeOffset MutedAt { get; set; }

    public string? Reason { get; set; }
}
