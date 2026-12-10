namespace SipatOnline.Engagement.Application.Chat.Moderation;

public sealed record ReportChatMessageCommand(long MessageId, string? Reason, string? About);
