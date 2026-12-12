namespace SipatOnline.Engagement.Endpoints.Chat;

public sealed record ChatMuteRequest(bool Muted, string? Reason = null);
