namespace SipatOnline.Engagement.Application.Chat.Conversation;

public sealed record SendChatMessageCommand(string? Group, string? Text);
