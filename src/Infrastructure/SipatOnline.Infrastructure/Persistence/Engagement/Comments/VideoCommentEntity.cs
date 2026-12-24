namespace SipatOnline.Infrastructure.Persistence.Engagement.Comments;

/// <summary>
/// What someone wrote under a video of a training, or an answer to it. It belongs to the video inside the training, not
/// to the lesson: a day published again gives its lessons new ids, and the comments stay where they are. A removed
/// comment keeps its text until the retention ends, so who moderates can still read what was said.
/// </summary>
public sealed class VideoCommentEntity
{
    public long Id { get; set; }

    public Guid TenantId { get; set; }

    /// <summary>The training: a video that is in two trainings has the comments of each one apart.</summary>
    public Guid SipatEventId { get; set; }

    /// <summary>The video, as its lessons name it (see <c>LessonReference</c>).</summary>
    public string VideoReference { get; set; } = string.Empty;

    /// <summary>The video's name when the comment was written, for the moderation's list.</summary>
    public string VideoTitle { get; set; } = string.Empty;

    /// <summary>The comment this one answers; null for a comment. Answers have a single level.</summary>
    public long? ParentId { get; set; }

    public Guid AuthorId { get; set; }

    /// <summary>Written by the operation (shown as "Equipe SIPAT Online"), not by someone of the company.</summary>
    public bool FromOperation { get; set; }

    /// <summary>Written by who administers the company: it shows a mark beside the name.</summary>
    public bool FromCompany { get; set; }

    public string Body { get; set; } = string.Empty;

    /// <summary>
    /// A participant asks something: a comment with a question mark, never an answer nor what the company or the operation
    /// writes. The database works it out from the row, so it is right whoever wrote it, an older version of the API included.
    /// </summary>
    public bool IsQuestion { get; private set; }

    public DateTimeOffset SentAt { get; set; }

    public DateTimeOffset? RemovedAt { get; set; }

    public Guid? RemovedBy { get; set; }

    /// <summary>Out of everyone's sight while the moderation looks at a serious report; it comes back or is removed.</summary>
    public DateTimeOffset? HiddenAt { get; set; }

    /// <summary>Kept past its time as evidence, until the operation says the case is over.</summary>
    public DateTimeOffset? PreservedAt { get; set; }
}
