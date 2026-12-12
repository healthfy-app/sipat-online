using System.Globalization;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Chat;

/// <summary>Every act of moderation, and every attempt refused, goes to the audit trail. What a message said never does.</summary>
public sealed class ChatAudit(IAuditTrail audit, ICurrentActor actor, TimeProvider clock)
{
    public Task MessageAsync(ChatViewer viewer, string action, long messageId, CancellationToken cancellationToken) =>
        WriteAsync(viewer, action, "chat-message", messageId.ToString(CultureInfo.InvariantCulture), cancellationToken);

    public Task PersonAsync(ChatViewer viewer, string action, Guid user, CancellationToken cancellationToken) =>
        WriteAsync(viewer, action, "user", user.ToString("D"), cancellationToken);

    public Task WriteAsync(ChatViewer viewer, string action, string subjectType, string subjectId, CancellationToken cancellationToken) =>
        audit.WriteAsync(new AuditRecord(viewer.User.ToString("D"), new TenantId(viewer.Tenant), action, subjectType, subjectId, clock.GetUtcNow()), cancellationToken);

    /// <summary>What the operation does from outside the companies: for one of them, or for all (no company).</summary>
    public Task OperationAsync(Guid? company, string action, string subjectType, string subjectId, DateTimeOffset now, CancellationToken cancellationToken) =>
        audit.WriteAsync(new AuditRecord(actor.UserId!, company is { } id ? new TenantId(id) : null, action, subjectType, subjectId, now), cancellationToken);
}
