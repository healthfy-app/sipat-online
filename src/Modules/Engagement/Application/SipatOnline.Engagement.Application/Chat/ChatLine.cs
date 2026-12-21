namespace SipatOnline.Engagement.Application.Chat;

/// <summary>A message of the chat as it is kept: who wrote it, what, when, and whether it was taken down (removed or hidden).</summary>
public sealed record ChatLine(long Id, Guid AuthorId, bool FromOperation, string Body, DateTimeOffset SentAt, bool TakenDown);
