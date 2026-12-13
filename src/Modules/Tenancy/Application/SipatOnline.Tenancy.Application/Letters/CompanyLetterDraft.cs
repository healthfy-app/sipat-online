namespace SipatOnline.Tenancy.Application.Letters;

/// <summary>A letter as the screen asks for it. The channel is "email" or "whatsapp"; the look of the e-mail, "gray" or "forest", grey when it says none.</summary>
public sealed record CompanyLetterDraft(Guid CompanyId, string? CompanyName, bool IsClient, string? Channel, string? To, string? Subject, string? Text, string? Look);
