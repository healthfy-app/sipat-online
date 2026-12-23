namespace SipatOnline.Infrastructure.Persistence.Engagement.Chat;

/// <summary>How far a person has read a group. <see cref="GroupId"/> is the unit, or <see cref="Guid.Empty"/> for the general group.</summary>
public sealed class ChatReadEntity
{
    public Guid UserId { get; set; }

    public Guid TenantId { get; set; }

    public Guid GroupId { get; set; }

    public long LastReadId { get; set; }
}
