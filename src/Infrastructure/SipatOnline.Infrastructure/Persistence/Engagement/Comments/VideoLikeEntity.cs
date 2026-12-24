namespace SipatOnline.Infrastructure.Persistence.Engagement.Comments;

/// <summary>
/// Someone liked a video of a training. Like the comments, it belongs to the video inside the training, not to the
/// lesson: a day published again keeps its likes. There is no dislike: a like taken back is simply gone, with what was
/// written on it.
/// </summary>
public sealed class VideoLikeEntity
{
    public Guid TenantId { get; set; }

    public Guid SipatEventId { get; set; }

    /// <summary>The video, as its lessons name it (see <c>LessonReference</c>).</summary>
    public string VideoReference { get; set; } = string.Empty;

    public Guid UserId { get; set; }

    public DateTimeOffset LikedAt { get; set; }

    /// <summary>
    /// The comment of the like: what the person wrote in the small box that comes after liking. It is not one of the
    /// comments under the video: the colleagues do not read it, only the person, who administers the whole company and the
    /// operation.
    /// </summary>
    public string? Comment { get; set; }

    public DateTimeOffset? CommentedAt { get; set; }
}
