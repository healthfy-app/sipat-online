namespace SipatOnline.Engagement.Domain.Comments;

/// <summary>
/// A comment under a video, or an answer to one (<see cref="ParentId"/>). Answers are one level deep: the answer to an
/// answer joins the same conversation. A comment leaves sight when it is removed, or hidden while a serious report waits;
/// what a report or a removal touches is kept as evidence until someone decides.
/// </summary>
public sealed class CommentEntry
{
    public CommentEntry(long id, CommentVoice voice, CommentPlace place, long? parentId, string body, DateTimeOffset sentAt, CommentModeration moderation)
    {
        (Id, ParentId, Body, SentAt) = (id, parentId, body, sentAt);
        (TenantId, AuthorId, FromOperation, FromCompany) = voice;
        (TrainingId, Video, VideoTitle) = place;
        (RemovedAt, RemovedBy, HiddenAt, PreservedAt) = moderation;
    }

    public long Id { get; private set; }
    public Guid TenantId { get; }
    public Guid TrainingId { get; }
    public string Video { get; }
    public string VideoTitle { get; }
    public long? ParentId { get; }
    public Guid AuthorId { get; }
    public bool FromOperation { get; }

    /// <summary>Said by the company: its administration, or a coordinator, answering as it.</summary>
    public bool FromCompany { get; }

    public string Body { get; }
    public DateTimeOffset SentAt { get; }
    public DateTimeOffset? RemovedAt { get; private set; }
    public Guid? RemovedBy { get; private set; }
    public DateTimeOffset? HiddenAt { get; private set; }
    public DateTimeOffset? PreservedAt { get; private set; }

    public bool InSight => RemovedAt is null && HiddenAt is null;

    /// <summary>The conversation it belongs to: its own, or the one of the comment it answers.</summary>
    public long ConversationId => ParentId ?? Id;

    public bool IsUnder(Guid training, string video) => TrainingId == training && Video == video;

    /// <summary>A new comment, numbered once it is kept (<see cref="Numbered"/>).</summary>
    public static CommentEntry Write(CommentVoice voice, CommentPlace place, long? parentId, string body, DateTimeOffset now) =>
        new(0, voice, place, parentId, body, now, CommentModeration.None);

    public void Numbered(long id)
    {
        if (Id != 0) throw new InvalidOperationException("A comment is numbered once.");
        Id = id;
    }

    /// <summary>Out of sight, with its answers. False when it already was.</summary>
    public bool Remove(Guid by, DateTimeOffset now)
    {
        if (RemovedAt is not null) return false;
        (RemovedAt, RemovedBy) = (now, by);
        return true;
    }

    /// <summary>
    /// Reported. Discrimination, harassment and threats leave sight at once and are kept as evidence, unless the
    /// moderation already looked at it and kept it (<paramref name="reviewed"/>): then it stays in sight, still kept.
    /// </summary>
    public void Reported(bool serious, bool reviewed, DateTimeOffset now)
    {
        if (!serious) return;
        if (!reviewed) HiddenAt ??= now;
        PreservedAt ??= now;
    }

    /// <summary>The moderation looked and left it: back in sight. What the author took back stays kept; what is fine is evidence of nothing.</summary>
    public void Kept()
    {
        HiddenAt = null;
        if (RemovedAt is null) PreservedAt = null;
    }

    /// <summary>The case is over: it goes back to the normal time, and is then deleted.</summary>
    public void Released() => PreservedAt = null;
}
