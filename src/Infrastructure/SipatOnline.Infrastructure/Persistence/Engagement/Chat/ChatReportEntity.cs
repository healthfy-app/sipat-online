using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Infrastructure.Persistence.Engagement.Chat;

/// <summary>Someone of the group told the moderation about a message.</summary>
public sealed class ChatReportEntity
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public long MessageId { get; set; }

    public Guid ReporterId { get; set; }

    /// <summary>What the report is about (see <see cref="ReportCategory"/>).</summary>
    public string Category { get; set; } = ReportCategory.Other;

    /// <summary>Nobody writes or reads it any more: the column waits for the migration that drops it.</summary>
    public string? Reason { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? ResolvedAt { get; set; }

    public Guid? ResolvedBy { get; set; }
}
