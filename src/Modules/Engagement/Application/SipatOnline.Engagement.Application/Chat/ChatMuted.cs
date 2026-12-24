namespace SipatOnline.Engagement.Application.Chat;

public sealed record ChatMuted(Guid UserId, string Name, DateTimeOffset MutedAt);
