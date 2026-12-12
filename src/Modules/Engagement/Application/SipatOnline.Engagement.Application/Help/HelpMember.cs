namespace SipatOnline.Engagement.Application.Help;

/// <summary>An account, as the help needs to know it: the company it is of, and whether it still enters.</summary>
public sealed record HelpMember(Guid? TenantId, bool IsActive);
