using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Domain.Comments;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Comments;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>The comments under a video as the participants read them: a page with the first answers of each, and the rest of the answers.</summary>
public sealed class CommentPageReading(PlatformDbContext db, CommentAuthors authors, CommentTotals totals)
{
    public async Task<VideoCommentPage> PageAsync(CommentViewer viewer, CommentPlace place, long? before, CancellationToken cancellationToken)
    {
        var visible = InSight().Where(item => item.SipatEventId == place.Training && item.VideoReference == place.Video);
        var answers = InSight();
        var roots = await visible.Where(item => item.ParentId == null && (before == null || item.Id < before))
            .OrderByDescending(item => item.Id).Take(CommentLimits.PageSize + 1)
            .Select(item => new { Comment = item, ReplyCount = answers.Count(reply => reply.ParentId == item.Id) }).ToListAsync(cancellationToken);
        // the first answers of the comments of this page only: asked together with the page, the database numbered
        // every answer of the company on every visit, slower each day the company comments more
        var pageIds = roots.Take(CommentLimits.PageSize).Select(row => row.Comment.Id).ToArray();
        var firstAnswers = pageIds.Length == 0 ? [] : await answers
            .Where(reply => reply.ParentId != null && pageIds.Contains(reply.ParentId.Value))
            .GroupBy(reply => reply.ParentId)
            .Select(group => group.OrderBy(reply => reply.Id).Take(CommentLimits.FirstReplies).ToList())
            .ToListAsync(cancellationToken);
        var answersOf = firstAnswers.SelectMany(items => items).ToLookup(reply => reply.ParentId!.Value);
        var rows = roots.Select(row => new { row.Comment, row.ReplyCount, Replies = answersOf[row.Comment.Id].ToList() }).ToList();
        // a first page that is also the last one says by itself how many there are
        var total = before is null && rows.Count <= CommentLimits.PageSize ? rows.Count
            : await totals.CountAsync(viewer.Tenant, place, visible.Where(item => item.ParentId == null), cancellationToken);
        var shown = rows.Take(CommentLimits.PageSize).ToArray();
        var everyone = shown.SelectMany(row => row.Replies.Prepend(row.Comment)).ToArray();
        var names = await authors.OfAsync(everyone, cancellationToken);
        var likes = await LikesAsync(viewer, everyone.Select(item => item.Id), cancellationToken);
        return new VideoCommentPage(true, viewer.Muted, viewer.Moderates, viewer.Name, viewer.Picture, total,
            shown.Select(row => Liked(Shown(row.Comment, viewer, names, row.ReplyCount,
                row.Replies.Select(reply => Liked(Shown(reply, viewer, names), likes)).ToArray()), likes)).ToArray(),
            rows.Count > CommentLimits.PageSize);
    }

    public async Task<IReadOnlyList<VideoComment>> RepliesAsync(CommentViewer viewer, long commentId, long? after, CancellationToken cancellationToken)
    {
        var rows = await InSight().Where(item => item.ParentId == commentId && (after == null || item.Id > after))
            .OrderBy(item => item.Id).Take(CommentLimits.ReplyPageSize).ToListAsync(cancellationToken);
        var names = await authors.OfAsync(rows, cancellationToken);
        var likes = await LikesAsync(viewer, rows.Select(item => item.Id), cancellationToken);
        return rows.Select(item => Liked(Shown(item, viewer, names), likes)).ToArray();
    }

    private IQueryable<VideoCommentEntity> InSight() => db.VideoComments.AsNoTracking().Where(item => item.RemovedAt == null && item.HiddenAt == null);

    /// <summary>How many liked each of these comments, and which of them the person liked.</summary>
    private async Task<IReadOnlyDictionary<long, (int Count, bool Mine)>> LikesAsync(CommentViewer viewer, IEnumerable<long> ids, CancellationToken cancellationToken)
    {
        var asked = ids.Distinct().ToArray();
        if (asked.Length == 0) return new Dictionary<long, (int, bool)>();
        return (await db.CommentLikes.AsNoTracking().Where(item => asked.Contains(item.CommentId)).GroupBy(item => item.CommentId)
                .Select(group => new { group.Key, Count = group.Count(), Mine = group.Any(item => item.UserId == viewer.User) }).ToListAsync(cancellationToken))
            .ToDictionary(item => item.Key, item => (item.Count, item.Mine));
    }

    private static VideoComment Liked(VideoComment comment, IReadOnlyDictionary<long, (int Count, bool Mine)> likes) =>
        likes.TryGetValue(comment.Id, out var like) ? comment with { Likes = like.Count, Liked = like.Mine } : comment;

    private static VideoComment Shown(VideoCommentEntity comment, CommentViewer viewer, IReadOnlyDictionary<Guid, CommentAuthor> names,
        int replyCount = 0, IReadOnlyList<VideoComment>? replies = null)
    {
        var author = CommentAuthor.Of(names.GetValueOrDefault(comment.AuthorId), comment.FromOperation);
        return new VideoComment(comment.Id, author.Name, author.Picture, comment.AuthorId == viewer.User, comment.FromOperation,
            comment.FromCompany, comment.Body, comment.SentAt, replyCount, replies ?? []);
    }
}
