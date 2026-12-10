namespace SipatOnline.Engagement.Application.Chat.Conversation;

public sealed record MarkChatReadCommand(string? Group, long LastId);
