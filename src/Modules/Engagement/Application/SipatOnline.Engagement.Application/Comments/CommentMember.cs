namespace SipatOnline.Engagement.Application.Comments;

/// <summary>An account as the comments need it: its name and picture, whether it still enters, and how the company stands.</summary>
/// <param name="Muted">Silenced in this company: reads, and writes neither comments nor in the chat.</param>
/// <param name="Enabled">The company is active, has the comments in its plan and has not switched them off.</param>
public sealed record CommentMember(string Name, string? Picture, bool IsActive, Guid? TenantId, bool Muted, bool Enabled);
