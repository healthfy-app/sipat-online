namespace SipatOnline.Engagement.Application.Comments.Moderation;

public sealed record MutePersonCommand(Guid UserId, bool Muted);
