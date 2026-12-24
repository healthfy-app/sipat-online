namespace SipatOnline.Engagement.Domain.Chat;

/// <summary>What was done to a message after it was sent, and why: removed, hidden while a serious report waits, kept as evidence.</summary>
public sealed record ChatPostModeration(DateTimeOffset? RemovedAt, Guid? RemovedBy, string? RemovalReason, DateTimeOffset? HiddenAt,
    DateTimeOffset? PreservedAt, string? PreservedReason)
{
    public static ChatPostModeration None { get; } = new(null, null, null, null, null, null);
}
