namespace SipatOnline.Engagement.Application.Chat.Conversation;

public sealed record ChatMessagesQuery(string? Group, long? After, long? Before);
