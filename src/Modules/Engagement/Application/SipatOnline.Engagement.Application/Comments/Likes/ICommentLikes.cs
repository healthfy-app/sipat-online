namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>The likes of the comments. Liking twice, or taking back what was not liked, changes nothing.</summary>
public interface ICommentLikes
{
    Task SetAsync(long commentId, CommentViewer viewer, bool liked, DateTimeOffset now, CancellationToken cancellationToken);

    Task<int> CountAsync(long commentId, CancellationToken cancellationToken);
}
