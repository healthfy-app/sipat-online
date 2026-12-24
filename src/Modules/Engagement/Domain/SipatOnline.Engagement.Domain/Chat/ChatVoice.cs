namespace SipatOnline.Engagement.Domain.Chat;

/// <summary>Who says something in the chat of a company: one of its people, or the operation inside it.</summary>
public sealed record ChatVoice(Guid TenantId, Guid AuthorId, bool FromOperation);
