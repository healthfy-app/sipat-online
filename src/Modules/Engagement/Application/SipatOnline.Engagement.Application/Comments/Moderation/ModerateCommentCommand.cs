namespace SipatOnline.Engagement.Application.Comments.Moderation;

/// <summary>What the moderation does to one comment.</summary>
public sealed record ModerateCommentCommand(long CommentId);
