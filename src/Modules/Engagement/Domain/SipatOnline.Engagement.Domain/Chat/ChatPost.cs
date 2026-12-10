namespace SipatOnline.Engagement.Domain.Chat;

/// <summary>
/// A message of a company's chat, in the general group (no unit) or in a unit's. It leaves sight when it is removed, or
/// hidden while a serious report waits; what a serious report touches is kept as evidence until someone decides.
/// </summary>
public sealed class ChatPost
{
    public const string SeriousReportReason = "Denúncia grave em análise";

    public ChatPost(long id, Guid tenantId, Guid? unitId, Guid authorId, bool fromOperation, string body, DateTimeOffset sentAt)
    {
        (Id, TenantId, UnitId, AuthorId, FromOperation, Body, SentAt) = (id, tenantId, unitId, authorId, fromOperation, body, sentAt);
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
    public static ChatPost Write(Guid tenant, Guid? unit, Guid author, bool fromOperation, string body, DateTimeOffset now) =>
        new(0, tenant, unit, author, fromOperation, body, now);

    /// <summary>How it was when it was read back.</summary>
    public static ChatPost Read(long id, Guid tenant, Guid? unit, Guid author, bool fromOperation, string body, DateTimeOffset sentAt,
        DateTimeOffset? removedAt, Guid? removedBy, string? removalReason, DateTimeOffset? hiddenAt, DateTimeOffset? preservedAt, string? preservedReason) =>
        new(id, tenant, unit, author, fromOperation, body, sentAt)
        {
            RemovedAt = removedAt,
            RemovedBy = removedBy,
            RemovalReason = removalReason,
            HiddenAt = hiddenAt,
            PreservedAt = preservedAt,
            PreservedReason = preservedReason
        };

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
        PreservedReason ??= SeriousReportReason;
    }

    /// <summary>The moderation left it where it is: back in sight, unless another report still waits.</summary>
    public void Dismissed(bool othersWait)
    {
        if (!othersWait) HiddenAt = null;
    }
}
