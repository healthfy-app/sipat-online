namespace SipatOnline.Tenancy.Application.Letters;

/// <summary>A letter as the screen asks for it. The channel is "email" or "whatsapp".</summary>
public sealed record CompanyLetterDraft(Guid CompanyId, string? CompanyName, bool IsClient, string? Channel, string? To, string? Subject, string? Text);
