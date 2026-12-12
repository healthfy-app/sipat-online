namespace SipatOnline.Engagement.Application.Comments.Threads;

public sealed record CommentRepliesQuery(long CommentId, long? After);
