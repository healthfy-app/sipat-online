namespace SipatOnline.Engagement.Application.Chat.Moderation;

public sealed record MuteChatPersonCommand(Guid UserId, bool Muted, string? Reason);
