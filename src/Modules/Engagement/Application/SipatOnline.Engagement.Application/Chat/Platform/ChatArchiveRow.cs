namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>A message as the export writes it.</summary>
public sealed record ChatArchiveRow(long Id, Guid? UnitId, Guid AuthorId, bool FromOperation, string Body, DateTimeOffset SentAt,
    DateTimeOffset? RemovedAt, Guid? RemovedBy, string? RemovalReason, DateTimeOffset? HiddenAt, DateTimeOffset? PreservedAt);
