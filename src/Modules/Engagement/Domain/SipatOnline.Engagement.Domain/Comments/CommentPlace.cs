namespace SipatOnline.Engagement.Domain.Comments;

/// <summary>A video inside a training: where a comment is.</summary>
public sealed record CommentPlace(Guid Training, string Video, string Title);
