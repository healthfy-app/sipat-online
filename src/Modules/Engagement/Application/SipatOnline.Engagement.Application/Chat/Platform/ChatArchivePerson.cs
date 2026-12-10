namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>Who wrote or removed, as the export names them. No company: the operation.</summary>
public sealed record ChatArchivePerson(string Name, string? Login, Guid? TenantId);
