namespace SipatOnline.Engagement.Domain.Chat;

/// <summary>When the moderation decided on a report, and who did.</summary>
public sealed record ChatComplaintDecision(DateTimeOffset? At, Guid? By)
{
    /// <summary>Nobody decided yet: the report waits.</summary>
    public static ChatComplaintDecision None { get; } = new(null, null);
}
