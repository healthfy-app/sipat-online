namespace SipatOnline.Engagement.Application.Comments;

/// <summary>The comments of a video, the newest first. <paramref name="Available"/> false: the company has them off.</summary>
public sealed record VideoCommentPage(bool Available, bool Muted, bool Moderates, string MyName, string? MyPicture, int Total,
    IReadOnlyList<VideoComment> Items, bool More)
{
    /// <summary>What is shown where the comments are off.</summary>
    public static VideoCommentPage Off(CommentViewer viewer) => new(false, false, false, viewer.Name, viewer.Picture, 0, [], false);
}
