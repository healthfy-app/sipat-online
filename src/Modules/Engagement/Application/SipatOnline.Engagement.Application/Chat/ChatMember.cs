namespace SipatOnline.Engagement.Application.Chat;

/// <summary>An account as the chat reads it.</summary>
public sealed record ChatMember(Guid? TenantId, Guid? UnitId, string Name, bool IsActive);
