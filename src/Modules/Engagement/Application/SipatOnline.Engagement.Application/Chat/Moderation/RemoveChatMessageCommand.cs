namespace SipatOnline.Engagement.Application.Chat.Moderation;

public sealed record RemoveChatMessageCommand(long MessageId, string? Reason);
