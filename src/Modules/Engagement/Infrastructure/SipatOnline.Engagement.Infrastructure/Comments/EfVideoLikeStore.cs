using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Application.Comments.Likes;
using SipatOnline.Engagement.Domain.Comments;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>The likes under the videos in the database. Other companies' likes are kept out by the global filter.</summary>
public sealed class EfVideoLikeStore(PlatformDbContext db) : IVideoLikeStore
{
    public async Task SetAsync(CommentViewer viewer, CommentPlace place, bool liked, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (liked)
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO comments."VideoLikes" ("TenantId","SipatEventId","VideoReference","UserId","LikedAt")
                VALUES ({viewer.Tenant},{place.Training},{place.Video},{viewer.User},{now})
                ON CONFLICT DO NOTHING
                """, cancellationToken);
            return;
        }

        await db.VideoLikes.Under(place).Where(item => item.UserId == viewer.User).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<bool> FeedbackAsync(CommentViewer viewer, CommentPlace place, string body, DateTimeOffset now, CancellationToken cancellationToken) =>
        await db.VideoLikes.Under(place).Where(item => item.UserId == viewer.User)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.Comment, body).SetProperty(item => item.CommentedAt, now), cancellationToken) > 0;
}
