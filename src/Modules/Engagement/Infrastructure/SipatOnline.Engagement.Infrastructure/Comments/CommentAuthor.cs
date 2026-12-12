using SipatOnline.Infrastructure.Comments;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>How the author of a comment shows.</summary>
public sealed record CommentAuthor(string Name, string? Picture, Guid? UnitId);
