namespace SipatOnline.Engagement.Domain.Comments;

/// <summary>What was done to a comment after it was written: removed, hidden while a serious report waits, kept as evidence.</summary>
public sealed record CommentModeration(DateTimeOffset? RemovedAt, Guid? RemovedBy, DateTimeOffset? HiddenAt, DateTimeOffset? PreservedAt)
{
    public static CommentModeration None { get; } = new(null, null, null, null);
}
