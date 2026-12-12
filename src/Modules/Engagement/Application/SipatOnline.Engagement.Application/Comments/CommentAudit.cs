using System.Globalization;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Comments;

/// <summary>What the comments leave in the history of the company.</summary>
public sealed class CommentAudit(IAuditTrail audit, TimeProvider clock)
{
    public Task CommentAsync(CommentViewer viewer, string action, long commentId, CancellationToken cancellationToken) =>
        WriteAsync(viewer, action, "video-comment", commentId.ToString(CultureInfo.InvariantCulture), cancellationToken);

    public Task WriteAsync(CommentViewer viewer, string action, string subjectType, string subjectId, CancellationToken cancellationToken) =>
        audit.WriteAsync(new AuditRecord(viewer.User.ToString("D"), new TenantId(viewer.Tenant), action, subjectType, subjectId, clock.GetUtcNow()), cancellationToken);
}
