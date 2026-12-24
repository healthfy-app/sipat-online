using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Application.Comments.Likes;
using SipatOnline.Engagement.Domain.Comments.Likes;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Comments;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Infrastructure.Persistence.Tenancy;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>
/// The likes and the comments of many companies, counted by the database. Every company is read as the operation reads
/// them, and every query keeps to the companies of the scope.
/// </summary>
public sealed class EfVideoLikeFigures(PlatformDbContext db, CommentOptions options) : IVideoLikeFigures
{
    public async Task<VideoLikeFigures> CountAsync(CompanyScope scope, VideoLikePeriod period, CancellationToken cancellationToken)
    {
        using var across = db.AcrossCompanies();
        var (since, before) = (period.Since, period.Before);
        var likes = db.VideoLikes.AsNoTracking().InScope(scope);
        var recent = since is null ? likes : likes.Where(like => like.LikedAt >= since);
        // one row per video and company: the totals, the filter and the companies beside each video all come from these
        var counts = await likes.GroupBy(like => new { like.VideoReference, like.TenantId }).Select(group => new VideoLikeCount(
            group.Key.VideoReference, group.Key.TenantId, group.Count(),
            group.Count(like => since == null || like.LikedAt >= since),
            group.Count(like => like.Comment != null && (since == null || like.LikedAt >= since)),
            group.Max(like => since == null || like.LikedAt >= since ? (DateTimeOffset?)like.LikedAt : null))).ToListAsync(cancellationToken);
        var people = await recent.Select(like => like.UserId).Distinct().CountAsync(cancellationToken);
        var likesBefore = since is null ? 0 : await likes.CountAsync(like => like.LikedAt >= before && like.LikedAt < since, cancellationToken);
        var days = await DaysAsync(likes, period, cancellationToken);
        var feedback = await Feedback(recent).Take(options.LikeReportFeedbacks).ToListAsync(cancellationToken);

        var said = InSight(scope);
        var talk = await said.Where(comment => since == null || comment.SentAt >= since).GroupBy(comment => comment.VideoReference)
            .Select(video => new VideoTalkCount(video.Key, video.Count(comment => comment.ParentId == null), video.Count(comment => comment.ParentId != null))).ToListAsync(cancellationToken);
        var likesOfComments = db.CommentLikes.AsNoTracking().InScope(scope).Where(like => since == null || like.LikedAt >= since);
        var commentLikes = await likesOfComments.CountAsync(like => said.Any(comment => comment.Id == like.CommentId), cancellationToken);
        var top = await likesOfComments.GroupBy(like => like.CommentId).Select(group => new { CommentId = group.Key, Likes = group.Count() })
            .Join(said, like => like.CommentId, comment => comment.Id, (like, comment) => new { Comment = comment, like.Likes })
            .OrderByDescending(item => item.Likes).ThenByDescending(item => item.Comment.Id).Take(options.LikeReportComments)
            .Select(item => new SaidComment(item.Comment.Id, item.Comment.ParentId, item.Comment.VideoReference, item.Comment.TenantId, item.Comment.AuthorId, item.Comment.FromOperation,
                item.Comment.Body, item.Comment.SentAt, item.Likes)).ToListAsync(cancellationToken);
        var names = await NamesAsync(counts.Select(count => count.CompanyId).Concat(feedback.Select(words => words.CompanyId)).Concat(top.Select(comment => comment.CompanyId)),
            feedback.Select(words => words.PersonId).Concat(top.Select(comment => comment.AuthorId)), cancellationToken);
        return new VideoLikeFigures(counts, people, likesBefore, days, talk, commentLikes, top, feedback, names);
    }

    public async Task<VideoSayings> SaidAsync(string video, CompanyScope scope, CancellationToken cancellationToken)
    {
        using var across = db.AcrossCompanies();
        var feedback = await Feedback(db.VideoLikes.AsNoTracking().InScope(scope).Where(like => like.VideoReference == video)).Take(options.LikeConversation).ToListAsync(cancellationToken);
        var said = db.VideoComments.AsNoTracking().InScope(scope).Where(comment => comment.VideoReference == video && comment.RemovedAt == null && comment.HiddenAt == null);
        var comments = await WithLikes(said.Where(comment => comment.ParentId == null).OrderByDescending(comment => comment.Id).Take(options.LikeConversation)).ToListAsync(cancellationToken);
        var ids = comments.Select(comment => comment.Id).ToArray();
        var answers = ids.Length == 0 ? []
            : await WithLikes(said.Where(comment => comment.ParentId != null && ids.Contains(comment.ParentId.Value)).OrderBy(comment => comment.Id)).ToListAsync(cancellationToken);
        var everything = comments.Concat(answers).ToArray();
        var names = await NamesAsync(feedback.Select(words => words.CompanyId).Concat(everything.Select(comment => comment.CompanyId)),
            feedback.Select(words => words.PersonId).Concat(everything.Select(comment => comment.AuthorId)), cancellationToken);
        return new VideoSayings(feedback, comments, answers, names);
    }

    /// <summary>The likes of each day of the chart, counted by the day it was in Brasília.</summary>
    private static Task<Dictionary<DateOnly, int>> DaysAsync(IQueryable<VideoLikeEntity> likes, VideoLikePeriod period, CancellationToken cancellationToken)
    {
        var (since, offset) = (period.ChartSince, Brasilia.Offset);
        return likes.Where(like => like.LikedAt >= since).GroupBy(like => DateOnly.FromDateTime((like.LikedAt + offset).UtcDateTime))
            .Select(day => new { day.Key, Likes = day.Count() }).ToDictionaryAsync(day => day.Key, day => day.Likes, cancellationToken);
    }

    /// <summary>The likes that came with words, the newest words first.</summary>
    private static IQueryable<LikeFeedback> Feedback(IQueryable<VideoLikeEntity> likes) => likes.Where(like => like.Comment != null).OrderByDescending(like => like.CommentedAt)
        .Select(like => new LikeFeedback(like.VideoReference, like.TenantId, like.UserId, like.Comment!, like.CommentedAt ?? like.LikedAt));

    /// <summary>The comments and answers everyone reads: an answer counts while the comment it answers is still there.</summary>
    private IQueryable<VideoCommentEntity> InSight(CompanyScope scope) => db.VideoComments.AsNoTracking().InScope(scope).Where(comment => comment.RemovedAt == null && comment.HiddenAt == null &&
        (comment.ParentId == null || db.VideoComments.Any(parent => parent.Id == comment.ParentId && parent.RemovedAt == null && parent.HiddenAt == null)));

    private IQueryable<SaidComment> WithLikes(IQueryable<VideoCommentEntity> comments) => comments.Select(comment => new SaidComment(comment.Id, comment.ParentId, comment.VideoReference,
        comment.TenantId, comment.AuthorId, comment.FromOperation, comment.Body, comment.SentAt, db.CommentLikes.Count(like => like.CommentId == comment.Id)));

    private async Task<SpokenNames> NamesAsync(IEnumerable<Guid> companies, IEnumerable<Guid> people, CancellationToken cancellationToken)
    {
        var (companyIds, personIds) = (companies.Distinct().ToArray(), people.Distinct().ToArray());
        return new SpokenNames(await db.Tenants.Where(company => companyIds.Contains(company.Id)).NamesAsync(cancellationToken),
            await db.Users.Where(user => personIds.Contains(user.Id)).NamesAsync(cancellationToken));
    }
}
