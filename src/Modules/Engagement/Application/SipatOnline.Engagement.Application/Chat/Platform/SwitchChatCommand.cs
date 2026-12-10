namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>Turns the chat of a company on or off.</summary>
public sealed record SwitchChatCommand(Guid CompanyId, bool Enabled);
