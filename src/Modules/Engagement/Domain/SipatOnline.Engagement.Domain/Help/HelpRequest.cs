namespace SipatOnline.Engagement.Domain.Help;

/// <summary>
/// Someone asked for help, and whose turn it is. A person asks the administration of their own company; the
/// administration asks the operation for support (<see cref="ToOperation"/>), maybe about one of the first
/// (<see cref="OriginId"/>). Each message moves the turn: who asked makes it wait, who answers makes it answered.
/// </summary>
public sealed class HelpRequest
{
    public HelpRequest(long id, Guid tenantId, Guid requesterId, bool toOperation, long? originId, string subject, string excerpt, HelpStatus status,
        DateTimeOffset openedAt, DateTimeOffset lastMessageAt, DateTimeOffset? waitingSince, DateTimeOffset? firstAnsweredAt, DateTimeOffset? closedAt,
        Guid? closedBy, long lastAnswerId, long requesterReadId, string? page, string? device, Guid? articleId)
    {
        (Id, TenantId, RequesterId, ToOperation, OriginId, Subject, Excerpt, Status) = (id, tenantId, requesterId, toOperation, originId, subject, excerpt, status);
        (OpenedAt, LastMessageAt, WaitingSince, FirstAnsweredAt, ClosedAt, ClosedBy) = (openedAt, lastMessageAt, waitingSince, firstAnsweredAt, closedAt, closedBy);
        (LastAnswerId, RequesterReadId, Page, Device, ArticleId) = (lastAnswerId, requesterReadId, page, device, articleId);
    }

    public long Id { get; private set; }
    public Guid TenantId { get; }
    public Guid RequesterId { get; }
    public bool ToOperation { get; }
    public long? OriginId { get; }
    public string Subject { get; }
    public string Excerpt { get; }
    public HelpStatus Status { get; private set; }
    public DateTimeOffset OpenedAt { get; }
    public DateTimeOffset LastMessageAt { get; private set; }
    public DateTimeOffset? WaitingSince { get; private set; }
    public DateTimeOffset? FirstAnsweredAt { get; private set; }
    public DateTimeOffset? ClosedAt { get; private set; }
    public Guid? ClosedBy { get; private set; }
    public long LastAnswerId { get; private set; }
    public long RequesterReadId { get; private set; }
    public string? Page { get; }
    public string? Device { get; }
    public Guid? ArticleId { get; private set; }

    public bool IsClosed => Status == HelpStatus.Closed;

    /// <summary>There is an answer the side that asked has not read.</summary>
    public bool HasUnreadAnswer => LastAnswerId > RequesterReadId;

    /// <summary>A new request, waiting for who answers. It has its number once it is kept (<see cref="Numbered"/>).</summary>
    public static HelpRequest Open(Guid tenant, Guid requester, bool toOperation, long? originId, string subject, string body, string? page, string? device,
        DateTimeOffset now) => new(0, tenant, requester, toOperation, originId, subject, HelpWords.ExcerptOf(body), HelpStatus.Waiting, now, now, now,
        null, null, null, 0, 0, page, device, null);

    public void Numbered(long id)
    {
        if (Id != 0) throw new InvalidOperationException("A request is numbered once.");
        Id = id;
    }

    /// <summary>Who asked wrote again: it waits again, even one that had ended, and keeps waiting since the first time.</summary>
    public void Asked(DateTimeOffset now)
    {
        Reopen(now);
        Status = HelpStatus.Waiting;
        WaitingSince ??= now;
    }

    /// <summary>Who answers wrote, in the message of this number: it is the turn of who asked, and there is something they have not read.</summary>
    public void Answered(long messageId, DateTimeOffset now)
    {
        Reopen(now);
        Status = HelpStatus.Answered;
        WaitingSince = null;
        FirstAnsweredAt ??= now;
        LastAnswerId = messageId;
    }

    /// <summary>It is over, for whichever side says so; what was said stays, and writing in it opens it again. False when it already was.</summary>
    public bool Close(Guid by, DateTimeOffset now)
    {
        if (IsClosed) return false;
        Status = HelpStatus.Closed;
        WaitingSince = null;
        ClosedAt = now;
        ClosedBy = by;
        return true;
    }

    /// <summary>The side that asked has read up to here. It never goes back, nor past what there is. False when nothing changed.</summary>
    public bool ReadUpTo(long lastId)
    {
        var read = Math.Min(lastId, LastAnswerId);
        if (read <= RequesterReadId) return false;
        RequesterReadId = read;
        return true;
    }

    /// <summary>The frequent question that came out of it.</summary>
    public void Became(Guid articleId) => ArticleId = articleId;

    private void Reopen(DateTimeOffset now)
    {
        LastMessageAt = now;
        ClosedAt = null;
        ClosedBy = null;
    }
}
