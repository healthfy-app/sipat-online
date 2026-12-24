namespace SipatOnline.Engagement.Application.Comments.Moderation;

/// <summary>Someone told the moderation about a comment.</summary>
public sealed record CommentReport(Guid Id, Guid TenantId, long CommentId, Guid ReporterId, string Category, DateTimeOffset CreatedAt);
