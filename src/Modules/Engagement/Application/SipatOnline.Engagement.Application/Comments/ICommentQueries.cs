using SipatOnline.Engagement.Application.Comments.Moderation;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments;

/// <summary>How the comments are read: under a video, the answers of one, and the moderation's desk.</summary>
public interface ICommentQueries
{
    /// <summary>A page of the comments under a video, before <paramref name="before"/>, with their first answers.</summary>
    Task<VideoCommentPage> PageAsync(CommentViewer viewer, CommentPlace place, long? before, CancellationToken cancellationToken);

    /// <summary>The answers of a comment, the oldest first, after the one given.</summary>
    Task<IReadOnlyList<VideoComment>> RepliesAsync(CommentViewer viewer, long commentId, long? after, CancellationToken cancellationToken);

    Task<CommentDesk> DeskAsync(CommentViewer viewer, CommentDeskFilter filter, CancellationToken cancellationToken);

    Task<CommentAttention> AttentionAsync(CommentViewer viewer, CancellationToken cancellationToken);

    /// <summary>Who of the people reached is silenced, by name.</summary>
    Task<IReadOnlyList<CommentMuted>> MutedAsync(CommentViewer viewer, CancellationToken cancellationToken);
}
