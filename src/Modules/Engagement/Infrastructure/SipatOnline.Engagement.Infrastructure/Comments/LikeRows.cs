using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments.Likes;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Comments;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>What the page of the likes is made of. Its numbers and the lists behind them read these rows, so they cannot disagree.</summary>
internal static class LikeRows
{
    public static IQueryable<VideoLikeEntity> LikesIn(this PlatformDbContext db, CompanyScope scope, VideoLikePeriod period)
    {
        var likes = db.VideoLikes.AsNoTracking().InScope(scope);
        return period.Since is { } since ? likes.Where(like => like.LikedAt >= since) : likes;
    }

    /// <summary>The comments and answers everyone reads: an answer counts while the comment it answers is still there.</summary>
    public static IQueryable<VideoCommentEntity> CommentsInSight(this PlatformDbContext db, CompanyScope scope) => db.VideoComments.AsNoTracking().InScope(scope)
        .Where(comment => comment.RemovedAt == null && comment.HiddenAt == null &&
            (comment.ParentId == null || db.VideoComments.Any(parent => parent.Id == comment.ParentId && parent.RemovedAt == null && parent.HiddenAt == null)));

    public static IQueryable<CommentLikeEntity> LikesOfCommentsIn(this PlatformDbContext db, CompanyScope scope, VideoLikePeriod period)
    {
        var likes = db.CommentLikes.AsNoTracking().InScope(scope);
        return period.Since is { } since ? likes.Where(like => like.LikedAt >= since) : likes;
    }
}
