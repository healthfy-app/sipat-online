using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Comments;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>A comment leaves with its whole thread: its answers, and the reports and the likes of each.</summary>
internal static class CommentThreads
{
    /// <summary>Deletes the threads these comments start, except where one of the thread is kept as evidence.</summary>
    public static Task<int> DeleteThreadsAsync(this PlatformDbContext db, IQueryable<VideoCommentEntity> comments, CancellationToken cancellationToken) =>
        comments.Where(item => item.ParentId == null && item.PreservedAt == null &&
            !db.VideoComments.Any(reply => reply.ParentId == item.Id && reply.PreservedAt != null)).ExecuteDeleteAsync(cancellationToken);
}
