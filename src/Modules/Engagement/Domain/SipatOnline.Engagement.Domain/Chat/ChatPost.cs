namespace SipatOnline.Engagement.Domain.Chat;

/// <summary>
/// A message of a company's chat, in the general group (no unit) or in a unit's. It leaves sight when it is removed, or
/// hidden while a serious report waits; what a serious report touches is kept as evidence until someone decides.
/// </summary>
public sealed class ChatPost
{
    public ChatPost(long id, ChatVoice voice, Guid? unitId, string body, DateTimeOffset sentAt, ChatPostModeration moderation)
    {
        (Id, UnitId, Body, SentAt) = (id, unitId, body, sentAt);
        (TenantId, AuthorId, FromOperation) = voice;
        (RemovedAt, RemovedBy, RemovalReason, HiddenAt, PreservedAt, PreservedReason) = moderation;
    }

    public long Id { get; private set; }
    public Guid TenantId { get; }
    public Guid? UnitId { get; }
    public Guid AuthorId { get; }
    public bool FromOperation { get; }
    public string Body { get; }
    public DateTimeOffset SentAt { get; }
    public DateTimeOffset? RemovedAt { get; private set; }
    public Guid? RemovedBy { get; private set; }
    public string? RemovalReason { get; private set; }
    public DateTimeOffset? HiddenAt { get; private set; }
    public DateTimeOffset? PreservedAt { get; private set; }
    public string? PreservedReason { get; private set; }

    /// <summary>A new message, numbered when it is kept.</summary>
    public static ChatPost Write(ChatVoice voice, Guid? unit, string body, DateTimeOffset now) => new(0, voice, unit, body, now, ChatPostModeration.None);

    public void Numbered(long id) => Id = id;

    /// <summary>Takes it away. False when it already was.</summary>
    public bool Remove(Guid by, string? reason, DateTimeOffset now)
    {
        if (RemovedAt is not null) return false;
        (RemovedAt, RemovedBy, RemovalReason) = (now, by, reason);
        return true;
    }

    /// <summary>
    /// Someone reported it. A serious report hides it at once (unless the moderation already looked at it and kept it)
    /// and keeps it as evidence.
    /// </summary>
    public void Reported(bool serious, bool reviewed, DateTimeOffset now)
    {
        if (!serious) return;
        if (!reviewed) HiddenAt ??= now;
        PreservedAt ??= now;
        PreservedReason ??= ChatWords.SeriousReport;
    }

    /// <summary>
    /// The moderation left it where it is: back in sight, unless another report still waits. What is fine is evidence of
    /// nothing and goes back to the normal time; what was taken away, or kept by an export for a case, stays kept.
    /// </summary>
    public void Dismissed(bool othersWait)
    {
        if (othersWait) return;
        HiddenAt = null;
        if (RemovedAt is null && PreservedReason == ChatWords.SeriousReport) (PreservedAt, PreservedReason) = (null, null);
    }
}
