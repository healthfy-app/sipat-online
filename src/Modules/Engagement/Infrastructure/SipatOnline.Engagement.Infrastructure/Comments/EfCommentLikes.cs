using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Application.Comments.Likes;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Engagement.Infrastructure.Comments;

public sealed class EfCommentLikes(PlatformDbContext db) : ICommentLikes
{
    public async Task SetAsync(long commentId, CommentViewer viewer, bool liked, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (liked)
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO comments."CommentLikes" ("CommentId","UserId","TenantId","LikedAt")
                VALUES ({commentId},{viewer.User},{viewer.Tenant},{now})
                ON CONFLICT DO NOTHING
                """, cancellationToken);
            return;
        }

        await db.CommentLikes.Where(item => item.CommentId == commentId && item.UserId == viewer.User).ExecuteDeleteAsync(cancellationToken);
    }

    public Task<int> CountAsync(long commentId, CancellationToken cancellationToken) =>
        db.CommentLikes.AsNoTracking().CountAsync(item => item.CommentId == commentId, cancellationToken);
}
