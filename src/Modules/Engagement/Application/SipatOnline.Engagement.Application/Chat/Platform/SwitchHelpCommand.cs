namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>Whether the people of the company ask its administration for help.</summary>
public sealed record SwitchHelpCommand(Guid CompanyId, bool Enabled);
