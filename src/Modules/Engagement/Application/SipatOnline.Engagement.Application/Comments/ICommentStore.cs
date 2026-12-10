using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments;

/// <summary>The comments, found and kept. What is found is changed and handed back with <see cref="Put"/>; a save keeps everything pending.</summary>
public interface ICommentStore
{
    /// <summary>A comment of the company, in sight or not.</summary>
    Task<CommentEntry?> FindAsync(long id, CancellationToken cancellationToken);

    /// <summary>
    /// A comment of the people the moderation reaches; with <paramref name="ownToo"/>, also what who moderates wrote,
    /// when the unit they work in is not one they coordinate.
    /// </summary>
    Task<CommentEntry?> FindModeratedAsync(CommentViewer viewer, long id, bool ownToo, CancellationToken cancellationToken);

    Task<bool> InSightAsync(long id, CancellationToken cancellationToken);

    /// <summary>The same comment from the same hand, kept a moment ago and still in sight: the same comment sent twice.</summary>
    Task<CommentEntry?> RepeatedAsync(CommentEntry draft, DateTimeOffset since, CancellationToken cancellationToken);

    /// <summary>Keeps a new comment right away, and numbers it.</summary>
    Task AddAsync(CommentEntry entry, CancellationToken cancellationToken);

    void Put(CommentEntry entry);

    Task SaveAsync(CancellationToken cancellationToken);
}
