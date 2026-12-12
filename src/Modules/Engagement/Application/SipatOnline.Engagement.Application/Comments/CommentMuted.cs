namespace SipatOnline.Engagement.Application.Comments;

public sealed record CommentMuted(Guid UserId, string Name, DateTimeOffset MutedAt);
