using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat;

/// <summary>Who is in the chat and how they stand there, read together.</summary>
public sealed record ChatSeat(ChatViewer Viewer, ChatStanding Standing);
