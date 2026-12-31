using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Comments.Likes.Lists;
using SipatOnline.Engagement.Domain.Comments.Likes;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Comments;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>
/// The likes and the comments of many companies by the name of who gave them, a page at a time: looked for, put in order
/// and cut by the database. Every query keeps to the companies of the scope.
/// </summary>
public sealed class EfVideoLikeLists(PlatformDbContext db) : IVideoLikeLists
{
    public async Task<Page<GivenLike>> LikesAsync(CompanyScope scope, LikesAsked which, ListAsked list, CancellationToken cancellationToken)
    {
        using var across = db.AcrossCompanies();
        var rows = Of(scope, which).WithPeople(db, like => like.UserId);
        if (list.Words is { } words)
        {
            var pattern = SearchPattern.Containing(words);
            rows = rows.Where(row => EF.Functions.ILike(row.Name!, pattern, SearchPattern.Escape) || EF.Functions.ILike(row.Login!, pattern, SearchPattern.Escape) ||
                EF.Functions.ILike(row.Fact.Comment!, pattern, SearchPattern.Escape));
        }

        var (column, down) = list.OrderOr(GivenLike.Latest);
        return await (column == LikeColumn.Name ? rows.By(row => row.Name, down) : rows.By(row => row.Fact.LikedAt, down))
            .ThenByDescending(row => row.Fact.LikedAt).ThenBy(row => row.Fact.UserId).ThenBy(row => row.Fact.VideoReference)
            .PageAsync(list.Page, row => new GivenLike(row.Fact.UserId, row.Name, row.Login, row.Fact.TenantId, row.Company, row.Fact.VideoReference, row.Fact.LikedAt, row.Fact.Comment, null), cancellationToken);
    }

    public async Task<Page<Liker>> PeopleAsync(CompanyScope scope, VideoLikePeriod period, ListAsked list, CancellationToken cancellationToken)
    {
        using var across = db.AcrossCompanies();
        var rows = db.LikesIn(scope, period).GroupBy(like => new { like.UserId, like.TenantId })
            .Select(given => new { given.Key.UserId, given.Key.TenantId, Likes = given.Count(), Feedbacks = given.Count(like => like.Comment != null), Last = given.Max(like => like.LikedAt) })
            .WithPeople(db, given => given.UserId).Named(list.Words);
        var (column, down) = list.OrderOr(Liker.Most);
        var ordered = column switch
        {
            LikerColumn.Name => rows.By(row => row.Name, down),
            LikerColumn.Feedbacks => rows.By(row => row.Fact.Feedbacks, down),
            LikerColumn.LikedAt => rows.By(row => row.Fact.Last, down),
            _ => rows.By(row => row.Fact.Likes, down),
        };
        return await ordered.ThenBy(row => row.Name).ThenBy(row => row.Fact.UserId)
            .PageAsync(list.Page, row => new Liker(row.Fact.UserId, row.Name, row.Login, row.Fact.TenantId, row.Company, row.Fact.Likes, row.Fact.Feedbacks, row.Fact.Last), cancellationToken);
    }

    public async Task<Page<LikedComment>> CommentsAsync(CompanyScope scope, VideoLikePeriod period, bool onlyLiked, ListAsked list, CancellationToken cancellationToken)
    {
        using var across = db.AcrossCompanies();
        var likes = db.LikesOfCommentsIn(scope, period);
        var comments = db.CommentsInSight(scope);
        if (onlyLiked) comments = comments.Where(comment => likes.Any(like => like.CommentId == comment.Id));
        else if (period.Since is { } since) comments = comments.Where(comment => comment.SentAt >= since);
        // the operation answers in every company and is of none: whose the comment is comes from the comment
        var rows = comments.LeftJoin(db.Tenants, comment => comment.TenantId, company => company.Id, (comment, company) => new
        {
            Comment = comment,
            Company = company!.Name,
            Likes = likes.Count(like => like.CommentId == comment.Id),
        }).WithPeople(db, said => said.Comment.AuthorId);
        if (list.Words is { } words)
        {
            var pattern = SearchPattern.Containing(words);
            rows = rows.Where(row => EF.Functions.ILike(row.Fact.Comment.Body, pattern, SearchPattern.Escape) ||
                (!row.Fact.Comment.FromOperation && EF.Functions.ILike(row.Name!, pattern, SearchPattern.Escape)));
        }

        var (column, down) = list.OrderOr(LikedComment.Latest);
        var ordered = column switch
        {
            // what the operation wrote has no name to be put in order by
            LikedCommentColumn.Author => rows.By(row => row.Fact.Comment.FromOperation ? null : row.Name, down),
            LikedCommentColumn.Likes => rows.By(row => row.Fact.Likes, down),
            _ => rows.By(row => row.Fact.Comment.SentAt, down),
        };
        return await ordered.ThenByDescending(row => row.Fact.Comment.Id)
            .PageAsync(list.Page, row => new LikedComment(row.Fact.Comment.Id, row.Fact.Comment.ParentId != null, row.Fact.Comment.AuthorId, row.Fact.Comment.FromOperation ? null : row.Name,
                row.Fact.Comment.FromOperation, row.Fact.Comment.TenantId, row.Fact.Company, row.Fact.Comment.VideoReference, row.Fact.Comment.Body, row.Fact.Comment.SentAt,
                row.Fact.Likes, null), cancellationToken);
    }

    public async Task<Page<CommentLiker>> OfCommentAsync(CompanyScope scope, long commentId, VideoLikePeriod period, ListAsked list, CancellationToken cancellationToken)
    {
        using var across = db.AcrossCompanies();
        var said = db.CommentsInSight(scope).Where(comment => comment.Id == commentId);
        var rows = db.LikesOfCommentsIn(scope, period).Where(like => said.Any(comment => comment.Id == like.CommentId)).WithPeople(db, like => like.UserId).Named(list.Words);
        var (column, down) = list.OrderOr(CommentLiker.Latest);
        return await (column == LikeColumn.Name ? rows.By(row => row.Name, down) : rows.By(row => row.Fact.LikedAt, down)).ThenBy(row => row.Fact.UserId)
            .PageAsync(list.Page, row => new CommentLiker(row.Fact.UserId, row.Name, row.Login, row.Fact.TenantId, row.Company, row.Fact.LikedAt), cancellationToken);
    }

    public async Task<Page<VideoWatcher>> WatchersAsync(CompanyScope scope, string video, ListAsked list, CancellationToken cancellationToken)
    {
        using var across = db.AcrossCompanies();
        var likes = db.VideoLikes.AsNoTracking().InScope(scope).Where(like => like.VideoReference == video);
        var lessons = db.LearningLessons.AsNoTracking().InScope(scope).Where(lesson => lesson.ProviderAssetReference == video);
        var rows = db.LearningProgress.AsNoTracking().Where(progress => lessons.Any(lesson => lesson.Id == progress.LessonId))
            .GroupBy(progress => new { progress.ParticipantId, progress.TenantId })
            .Select(seen => new
            {
                seen.Key.ParticipantId,
                seen.Key.TenantId,
                Last = seen.Max(progress => progress.LastAccessedAt),
                Watched = seen.Max(progress => progress.DurationMilliseconds == 0 ? 0 : progress.WatchedMilliseconds * 100 / progress.DurationMilliseconds),
                Liked = likes.Any(like => like.UserId == seen.Key.ParticipantId),
            })
            .WithPeople(db, seen => seen.ParticipantId).Named(list.Words);
        var (column, down) = list.OrderOr(VideoWatcher.Most);
        var ordered = column switch
        {
            WatcherColumn.Name => rows.By(row => row.Name, down),
            WatcherColumn.Liked => rows.By(row => row.Fact.Liked, down),
            WatcherColumn.LastAt => rows.By(row => row.Fact.Last, down),
            _ => rows.By(row => row.Fact.Watched, down),
        };
        return await ordered.ThenBy(row => row.Name).ThenBy(row => row.Fact.ParticipantId)
            .PageAsync(list.Page, row => new VideoWatcher(row.Fact.ParticipantId, row.Name, row.Login, row.Fact.TenantId, row.Company, (int)Math.Min(100, row.Fact.Watched), row.Fact.Liked, row.Fact.Last), cancellationToken);
    }

    private IQueryable<VideoLikeEntity> Of(CompanyScope scope, LikesAsked which)
    {
        var likes = which.Day is null ? db.LikesIn(scope, which.Period) : db.VideoLikes.AsNoTracking().InScope(scope);
        if (which.Day is { } day)
        {
            var (start, end) = (Brasilia.StartOf(day), Brasilia.StartOf(day.AddDays(1)));
            likes = likes.Where(like => like.LikedAt >= start && like.LikedAt < end);
        }

        if (which.Video is { } video) likes = likes.Where(like => like.VideoReference == video);
        return which.OnlyWithWords ? likes.Where(like => like.Comment != null) : likes;
    }
}
