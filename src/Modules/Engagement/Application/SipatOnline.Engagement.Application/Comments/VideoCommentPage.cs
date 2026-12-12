namespace SipatOnline.Engagement.Application.Comments;

/// <summary>The comments of a video, the newest first. <paramref name="Available"/> false: the company has them off.</summary>
public sealed record VideoCommentPage(bool Available, bool Muted, bool Moderates, string MyName, string? MyPicture, int Total,
    IReadOnlyList<VideoComment> Items, bool More);
