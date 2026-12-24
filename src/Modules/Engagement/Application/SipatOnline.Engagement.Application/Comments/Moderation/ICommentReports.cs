namespace SipatOnline.Engagement.Application.Comments.Moderation;

/// <summary>The reports of the comments. Each change is kept with the transaction it is made in.</summary>
public interface ICommentReports
{
    /// <summary>Adds a report. False when the same person had already reported the comment, even at this very moment: the first one stays.</summary>
    Task<bool> TryAddAsync(CommentReport report, CancellationToken cancellationToken);

    /// <summary>Whether the moderation already decided on a report of it.</summary>
    Task<bool> ReviewedAsync(long commentId, CancellationToken cancellationToken);

    /// <summary>The open reports of a comment are over.</summary>
    Task SettleAllAsync(long commentId, Guid by, DateTimeOffset now, CancellationToken cancellationToken);
}
