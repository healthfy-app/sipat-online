namespace SipatOnline.Engagement.Application.Chat;

/// <summary>A report that waits, with the message it is about, as both are kept.</summary>
public sealed record ReportedMessage(Guid ReportId, string Category, string? Reason, DateTimeOffset ReportedAt, long MessageId, Guid? UnitId, Guid AuthorId,
    bool FromOperation, string Body, bool Removed, bool Hidden);
