namespace SipatOnline.Engagement.Domain.Chat;

/// <summary>What one person reported about a message; over once the moderation decides.</summary>
public sealed class ChatComplaint
{
    public ChatComplaint(Guid id, Guid tenantId, long messageId, Guid reporterId, string category, string? reason, DateTimeOffset createdAt,
        DateTimeOffset? resolvedAt = null, Guid? resolvedBy = null)
    {
        (Id, TenantId, MessageId, ReporterId, Category, Reason, CreatedAt) = (id, tenantId, messageId, reporterId, category, reason, createdAt);
        (ResolvedAt, ResolvedBy) = (resolvedAt, resolvedBy);
    }

    public Guid Id { get; }
    public Guid TenantId { get; }
    public long MessageId { get; }
    public Guid ReporterId { get; }
    public string Category { get; }
    public string? Reason { get; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset? ResolvedAt { get; private set; }
    public Guid? ResolvedBy { get; private set; }

    public bool IsOpen => ResolvedAt is null;

    /// <summary>Over. False when it already was.</summary>
    public bool Resolve(Guid by, DateTimeOffset now)
    {
        if (!IsOpen) return false;
        (ResolvedAt, ResolvedBy) = (now, by);
        return true;
    }
}
