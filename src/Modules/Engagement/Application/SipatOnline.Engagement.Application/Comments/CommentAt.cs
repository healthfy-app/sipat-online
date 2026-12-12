using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments;

/// <summary>A comment, and who reached it.</summary>
public sealed record CommentAt(CommentViewer Viewer, CommentEntry Comment);
