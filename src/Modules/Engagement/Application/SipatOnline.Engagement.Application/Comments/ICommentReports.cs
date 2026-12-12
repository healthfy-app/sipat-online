namespace SipatOnline.Engagement.Application.Comments;

/// <summary>The reports of the comments.</summary>
public interface ICommentReports
{
    Task<bool> ReportedByAsync(long commentId, Guid reporter, CancellationToken cancellationToken);

    /// <summary>Whether the moderation already decided on a report of it.</summary>
    Task<bool> ReviewedAsync(long commentId, CancellationToken cancellationToken);

    void Add(CommentReport report);

    /// <summary>The open reports of a comment are over, for the next save.</summary>
    Task ResolveAsync(long commentId, Guid by, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Saves everything pending. The same person reporting twice at the same moment is no error: the other report stays.</summary>
    Task SaveAsync(CancellationToken cancellationToken);
}
