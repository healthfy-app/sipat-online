namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>A video the person liked, with the comment of the like when they wrote one.</summary>
public sealed record MyVideoReaction(Guid LessonId, bool Liked, string? Comment, DateTimeOffset? CommentedAt);
