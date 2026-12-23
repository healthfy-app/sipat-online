namespace SipatOnline.Infrastructure.Persistence.Engagement.Comments;

/// <summary>Someone told the moderation about a comment. The categories are the chat's (see <c>ReportCategory</c>).</summary>
public sealed class VideoCommentReportEntity
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public long CommentId { get; set; }

    public Guid ReporterId { get; set; }

    public string Category { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? ResolvedAt { get; set; }

    public Guid? ResolvedBy { get; set; }
}
