using Microsoft.EntityFrameworkCore;
using Npgsql;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Chat;

namespace SipatOnline.Infrastructure.Comments;

/// <summary>A comment as a participant sees it, with its first answers and how many there are.</summary>
public sealed record VideoComment(long Id, string Author, string? Picture, bool Mine, bool FromOperation, bool FromCompany, string Body,
    DateTimeOffset SentAt, int ReplyCount, IReadOnlyList<VideoComment> Replies);

/// <summary>The comments of a video, the newest first. <paramref name="Available"/> false: the company has them off.</summary>
public sealed record VideoCommentPage(bool Available, bool Muted, bool Moderates, string MyName, string? MyPicture, int Total,
    IReadOnlyList<VideoComment> Items, bool More);

/// <summary>
/// The comments under a video, on the participant's side: the people of the company who have the training read them,
/// write them and answer each other. Nobody of another company, or without the training, reaches them.
/// </summary>
public sealed class CommentService(PlatformDbContext db, CommentRules rules, TimeProvider clock)
{
    private const int PageSize = 10;
    private const int FirstReplies = 2;
    private const int ReplyPageSize = 50;

    public async Task<Result<VideoCommentPage>> ListAsync(Guid trackId, Guid lessonId, long? before, CancellationToken token)
    {
        var found = await rules.ViewerAsync(token);
        if (!found.IsSuccess) return Result<VideoCommentPage>.Failure(found.Error);
        var viewer = found.Value;
        if (!viewer.Enabled)
            return Result<VideoCommentPage>.Success(new VideoCommentPage(false, false, false, viewer.Name, viewer.Picture, 0, [], false));
        if (await PlaceAsync(viewer, trackId, lessonId, token) is not { } place) return NoVideo<VideoCommentPage>();

        var visible = Visible(viewer).Where(item => item.SipatEventId == place.Training && item.VideoReference == place.Video);
        var answers = Visible(viewer);
        var rows = await visible.Where(item => item.ParentId == null && (before == null || item.Id < before))
            .OrderByDescending(item => item.Id).Take(PageSize + 1)
            .Select(item => new
            {
                Comment = item,
                ReplyCount = answers.Count(reply => reply.ParentId == item.Id),
                Replies = answers.Where(reply => reply.ParentId == item.Id).OrderBy(reply => reply.Id).Take(FirstReplies).ToList()
            }).ToListAsync(token);
        // a first page that is also the last one says by itself how many there are
        var total = before is null && rows.Count <= PageSize ? rows.Count
            : await rules.TotalAsync(viewer, place, visible.Where(item => item.ParentId == null), token);
        var shown = rows.Take(PageSize).ToArray();
        var authors = await rules.AuthorsAsync(shown.SelectMany(row => row.Replies.Prepend(row.Comment)), token);
        return Result<VideoCommentPage>.Success(new VideoCommentPage(true, viewer.Muted, viewer.Moderates, viewer.Name, viewer.Picture, total,
            shown.Select(row => Shown(row.Comment, viewer, authors, row.ReplyCount,
                row.Replies.Select(reply => Shown(reply, viewer, authors)).ToArray())).ToArray(),
            rows.Count > PageSize));
    }

    /// <summary>The answers of a comment, the oldest first, after the one given.</summary>
    public async Task<Result<IReadOnlyList<VideoComment>>> RepliesAsync(long commentId, long? after, CancellationToken token)
    {
        var found = await ReachedAsync(commentId, token);
        if (!found.IsSuccess) return Result<IReadOnlyList<VideoComment>>.Failure(found.Error);
        var (viewer, _) = found.Value;
        var rows = await Visible(viewer).Where(item => item.ParentId == commentId && (after == null || item.Id > after))
            .OrderBy(item => item.Id).Take(ReplyPageSize).ToListAsync(token);
        var authors = await rules.AuthorsAsync(rows, token);
        return Result<IReadOnlyList<VideoComment>>.Success(rows.Select(item => Shown(item, viewer, authors)).ToArray());
    }

    /// <summary>Writes a comment under the video, or an answer when <paramref name="parentId"/> is given.</summary>
    public async Task<Result<VideoComment>> SendAsync(Guid trackId, Guid lessonId, string? text, long? parentId, CancellationToken token)
    {
        var found = await rules.ViewerAsync(token);
        if (!found.IsSuccess) return Result<VideoComment>.Failure(found.Error);
        var viewer = found.Value;
        if (await PlaceAsync(viewer, trackId, lessonId, token) is not { } place) return NoVideo<VideoComment>();
        long? root = null;
        if (parentId is { } asked)
        {
            var parent = await Visible(viewer).Where(item => item.Id == asked && item.SipatEventId == place.Training && item.VideoReference == place.Video)
                .Select(item => new { item.Id, item.ParentId }).SingleOrDefaultAsync(token);
            // the answer to an answer joins the same conversation
            root = parent?.ParentId ?? parent?.Id;
            if (root is null || !await Visible(viewer).AnyAsync(item => item.Id == root, token))
                return CommentRules.Failure<VideoComment>("comments.not_found", "O comentário que você respondeu não está mais aqui.");
        }

        var body = await rules.CheckAsync(viewer, text, token);
        if (!body.IsSuccess) return Result<VideoComment>.Failure(body.Error);
        var row = await rules.AddAsync(viewer, place, root, body.Value, token);
        return Result<VideoComment>.Success(new VideoComment(row.Id, viewer.Name, viewer.Picture, true, row.FromOperation, row.FromCompany,
            row.Body, row.SentAt, 0, []));
    }

    public async Task<Result<bool>> RemoveAsync(long commentId, CancellationToken token)
    {
        var found = await rules.ViewerAsync(token);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        var viewer = found.Value;
        var comment = await db.VideoComments.SingleOrDefaultAsync(item => item.Id == commentId && item.TenantId == viewer.Tenant, token);
        // their own words are always theirs to take back, even with the training over or the comments turned off
        if (comment is null || (comment.AuthorId != viewer.User && !await HasTrainingAsync(viewer, comment.SipatEventId, token)))
            return NotFound<bool>();
        return await rules.RemoveAsync(viewer, comment, token);
    }

    /// <summary>
    /// Tells the moderation about a comment. Discrimination, harassment and threats leave everyone's sight at once and
    /// are kept as evidence, until the moderation decides.
    /// </summary>
    public async Task<Result<bool>> ReportAsync(long commentId, string? about, CancellationToken token)
    {
        var found = await ReachedAsync(commentId, token);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        var (viewer, comment) = found.Value;
        if (comment.AuthorId == viewer.User)
            return CommentRules.Failure<bool>("comments.forbidden", "O comentário é seu: apague em vez de denunciar.");
        if (await db.VideoCommentReports.AnyAsync(item => item.CommentId == commentId && item.ReporterId == viewer.User, token))
            return Result<bool>.Success(true);

        var now = clock.GetUtcNow();
        var category = ChatReportCategory.Of(about);
        if (ChatReportCategory.IsSerious(category))
        {
            // what the moderation already looked at and kept is not hidden again by another report
            if (!await db.VideoCommentReports.AnyAsync(item => item.CommentId == commentId && item.ResolvedAt != null, token)) comment.HiddenAt ??= now;
            comment.PreservedAt ??= now;
        }

        db.VideoCommentReports.Add(new VideoCommentReportEntity
        {
            Id = Guid.NewGuid(),
            TenantId = viewer.Tenant,
            CommentId = commentId,
            ReporterId = viewer.User,
            Category = category,
            CreatedAt = now
        });
        await rules.WriteAsync(viewer, "comment.reported", commentId, token);
        try
        {
            await db.SaveChangesAsync(token);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // the same person reported it twice at the same moment: the other one is kept, with all it does
        }

        rules.ForgetTotal(comment);
        return Result<bool>.Success(true);
    }

    private IQueryable<VideoCommentEntity> Visible(CommentViewer viewer) => db.VideoComments.AsNoTracking()
        .Where(item => item.TenantId == viewer.Tenant && item.RemovedAt == null && item.HiddenAt == null);

    /// <summary>The video the person is watching, when the day is theirs; null when it is not.</summary>
    private async Task<CommentPlace?> PlaceAsync(CommentViewer viewer, Guid trackId, Guid lessonId, CancellationToken token) =>
        await (from assignment in db.LearningAssignments.AsNoTracking()
               join track in db.LearningTracks.AsNoTracking() on assignment.TrackId equals track.Id
               join lesson in db.LearningLessons.AsNoTracking() on track.CurrentRevisionId equals (Guid?)lesson.RevisionId
               where assignment.TenantId == viewer.Tenant && assignment.ParticipantId == viewer.User && assignment.TrackId == trackId &&
                   assignment.RevokedAt == null && track.TenantId == viewer.Tenant && lesson.TenantId == viewer.Tenant &&
                   lesson.TrackId == trackId && lesson.Id == lessonId
               select new CommentPlace(track.SipatEventId, lesson.ProviderAssetReference, lesson.Title)).FirstOrDefaultAsync(token);

    private Task<bool> HasTrainingAsync(CommentViewer viewer, Guid trainingId, CancellationToken token) =>
        db.LearningAssignments.AsNoTracking().AnyAsync(assignment => assignment.TenantId == viewer.Tenant &&
            assignment.ParticipantId == viewer.User && assignment.RevokedAt == null &&
            db.LearningTracks.Any(track => track.Id == assignment.TrackId && track.TenantId == viewer.Tenant && track.SipatEventId == trainingId), token);

    /// <summary>A comment this person can see: of a training they have, with nothing removed or hidden above it.</summary>
    private async Task<Result<Reached>> ReachedAsync(long commentId, CancellationToken token)
    {
        var found = await rules.ViewerAsync(token);
        if (!found.IsSuccess) return Result<Reached>.Failure(found.Error);
        var viewer = found.Value;
        if (!viewer.Enabled) return CommentRules.Failure<Reached>("comments.unavailable", "Os comentários estão desligados nesta empresa.");
        var comment = await db.VideoComments.SingleOrDefaultAsync(item => item.Id == commentId && item.TenantId == viewer.Tenant &&
            item.RemovedAt == null && item.HiddenAt == null, token);
        if (comment is null || (comment.ParentId is { } parent && !await Visible(viewer).AnyAsync(item => item.Id == parent, token)) ||
            !await HasTrainingAsync(viewer, comment.SipatEventId, token)) return NotFound<Reached>();
        return Result<Reached>.Success(new Reached(viewer, comment));
    }

    private sealed record Reached(CommentViewer Viewer, VideoCommentEntity Comment);

    private static VideoComment Shown(VideoCommentEntity comment, CommentViewer viewer, IReadOnlyDictionary<Guid, CommentAuthor> authors,
        int replyCount = 0, IReadOnlyList<VideoComment>? replies = null)
    {
        var author = CommentRules.AuthorOf(comment, authors);
        return new VideoComment(comment.Id, author.Name, author.Picture, comment.AuthorId == viewer.User, comment.FromOperation,
            comment.FromCompany, comment.Body, comment.SentAt, replyCount, replies ?? []);
    }

    private static Result<T> NoVideo<T>() where T : notnull =>
        CommentRules.Failure<T>("comments.not_found", "O vídeo não foi encontrado ou não está disponível para você.");

    private static Result<T> NotFound<T>() where T : notnull =>
        CommentRules.Failure<T>("comments.not_found", "O comentário não foi encontrado.");
}
