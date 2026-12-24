namespace SipatOnline.Engagement.Application.Comments.Moderation;

public sealed record CommentMuted(Guid UserId, string Name, DateTimeOffset MutedAt);
