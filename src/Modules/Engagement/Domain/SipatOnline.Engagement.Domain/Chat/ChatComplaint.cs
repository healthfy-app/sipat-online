using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Engagement.Domain.Chat;

/// <summary>What one person reported about a message; over once the moderation decides.</summary>
public sealed class ChatComplaint
{
    public ChatComplaint(Guid id, Guid tenantId, long messageId, Guid reporterId, string category, DateTimeOffset createdAt, ChatComplaintDecision decision)
    {
        (Id, TenantId, MessageId, ReporterId, Category, CreatedAt) = (id, tenantId, messageId, reporterId, category, createdAt);
        (ResolvedAt, ResolvedBy) = decision;
    }

    public Guid Id { get; }
    public Guid TenantId { get; }
    public long MessageId { get; }
    public Guid ReporterId { get; }

    /// <summary>What it is about (see <see cref="ReportCategory"/>).</summary>
    public string Category { get; }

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
