namespace SipatOnline.Engagement.Application.Comments.Threads;

public sealed record ReportCommentCommand(long CommentId, string? About);
