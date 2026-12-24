using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments;

/// <summary>The comments, found and kept.</summary>
public interface ICommentStore
{
    /// <summary>A comment of the company, in sight or not.</summary>
    Task<CommentEntry?> FindAsync(long id, CancellationToken cancellationToken);

    /// <summary>
    /// A comment of the people the moderation reaches; with <paramref name="ownToo"/>, also what who moderates wrote,
    /// when the unit they work in is not one they coordinate.
    /// </summary>
    Task<CommentEntry?> FindModeratedAsync(CommentViewer viewer, long id, bool ownToo, CancellationToken cancellationToken);

    /// <summary>Until the transaction ends nobody else changes the comment: what is found of it from here on is how it stands.</summary>
    Task HoldAsync(long id, CancellationToken cancellationToken);

    Task<bool> InSightAsync(long id, CancellationToken cancellationToken);

    /// <summary>The same comment from the same hand, kept a moment ago and still in sight: the same comment sent twice.</summary>
    Task<CommentEntry?> RepeatedAsync(CommentEntry draft, DateTimeOffset since, CancellationToken cancellationToken);

    /// <summary>Keeps a new comment right away, and numbers it.</summary>
    Task AddAsync(CommentEntry entry, CancellationToken cancellationToken);

    /// <summary>Keeps what a removal, a report or a decision changed in a comment.</summary>
    Task UpdateAsync(CommentEntry entry, CancellationToken cancellationToken);
}
