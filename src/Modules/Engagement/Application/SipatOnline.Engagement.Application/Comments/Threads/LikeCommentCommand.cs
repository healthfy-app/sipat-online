namespace SipatOnline.Engagement.Application.Comments.Threads;

public sealed record LikeCommentCommand(long CommentId, bool Liked);
