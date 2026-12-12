namespace SipatOnline.Engagement.Application.Comments.Moderation;

public sealed record ReplyCommentCommand(long CommentId, string? Text);
