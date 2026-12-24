using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat;

/// <summary>An account as the chat reads it, with the company of the address read in the same go (none when it does not exist).</summary>
public sealed record ChatMember(Guid? TenantId, Guid? UnitId, string Name, bool IsActive, ChatCompany? Company);
