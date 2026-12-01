using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure.Profile;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application;

namespace SipatOnline.Infrastructure.Comments;

/// <summary>Who is at the comments: in which company, and what they are there.</summary>
/// <param name="Moderates">Moderates under every video: the administration and the operation. A coordinator moderates in their own place, what is of their units' people.</param>
/// <param name="Reach">How far they reach in the moderation.</param>
public sealed record CommentViewer(Guid Tenant, Guid User, string Name, string? Picture, bool Operation, bool Moderates, bool Muted, bool Enabled, CompanyReach Reach);

/// <summary>How the author of a comment shows.</summary>
public sealed record CommentAuthor(string Name, string? Picture, Guid? UnitId);

/// <summary>A video inside a training: where a comment is.</summary>
public sealed record CommentPlace(Guid Training, string Video, string Title);

/// <summary>
/// What the participants' side and the moderation of the comments share: who is asking, what may be written (the chat's
/// own text guard, blocked words, pace and list of silenced people) and whose words each comment is.
/// </summary>
public sealed class CommentRules(PlatformDbContext db, ITenantContext tenantContext, ICurrentActor actor, ICompanyReach companyReach, IAuditTrail audit,
    ChatPulse pulse, IMemoryCache cache, TimeProvider clock)
{
    public const int MaximumLength = 1000;

    /// <summary>The same words again within this time are the same comment: a second tap, or a retry on a bad connection.</summary>
    private static readonly TimeSpan SameComment = TimeSpan.FromMinutes(2);

    private static readonly TimeSpan TotalKept = TimeSpan.FromSeconds(15);

    public async Task<Result<CommentViewer>> ViewerAsync(CancellationToken token)
    {
        if (tenantContext.CurrentTenantId is not { IsEmpty: false } tenant || !Guid.TryParse(actor.UserId, out var userId))
            return Failure<CommentViewer>("comments.forbidden", "Entre de novo para ver os comentários.");
        var tenantId = tenant.Value;
        var operation = actor.IsInRole(PlatformRoles.PlatformOperator);
        // the comments are of a plan: in a company whose plan has none they are off, whatever its switch says
        var inPlan = (int)PlanFeatures.From(PlanFeature.Comments);
        var found = await db.Users.AsNoTracking().Where(user => user.Id == userId).Select(user => new
        {
            user.DisplayName,
            user.IsActive,
            user.TenantId,
            Picture = db.UserPictures.Where(picture => picture.UserId == user.Id).Select(picture => picture.Version).FirstOrDefault(),
            Muted = db.ChatMutes.Any(mute => mute.TenantId == tenantId && mute.UserId == user.Id),
            Enabled = db.Tenants.Any(company => company.Id == tenantId && company.IsActive && !company.CommentsDisabled && company.Plan >= inPlan)
        }).SingleOrDefaultAsync(token);
        if (found is null || !found.IsActive || (!operation && found.TenantId != tenantId))
            return Failure<CommentViewer>("comments.forbidden", "Você não participa dos comentários desta empresa.");
        var reach = await companyReach.CurrentAsync(token);
        return Result<CommentViewer>.Success(new CommentViewer(tenantId, userId, operation ? ChatService.OperationName : found.DisplayName,
            operation || found.Picture is null ? null : UserPictureEntity.Link(userId, found.Picture), operation, reach.WholeCompany,
            !operation && found.Muted, found.Enabled, reach));
    }

    /// <summary>The video the person is watching, when the day is theirs and has opened; null when it is not, or has not.</summary>
    public async Task<CommentPlace?> PlaceAsync(CommentViewer viewer, Guid trackId, Guid lessonId, CancellationToken token)
    {
        var today = DayOpening.Today(clock);
        return await (from assignment in db.LearningAssignments.AsNoTracking()
                      join track in db.LearningTracks.AsNoTracking() on assignment.TrackId equals track.Id
                      join lesson in db.LearningLessons.AsNoTracking() on track.CurrentRevisionId equals (Guid?)lesson.RevisionId
                      where assignment.TenantId == viewer.Tenant && assignment.ParticipantId == viewer.User && assignment.TrackId == trackId &&
                          assignment.RevokedAt == null && track.TenantId == viewer.Tenant && lesson.TenantId == viewer.Tenant &&
                          lesson.TrackId == trackId && lesson.Id == lessonId && (track.OpensOn == null || track.OpensOn <= today)
                      select new CommentPlace(track.SipatEventId, lesson.ProviderAssetReference, lesson.Title)).FirstOrDefaultAsync(token);
    }

    /// <summary>The text as it will be kept, or why it cannot be: the same guard as the chat's.</summary>
    public async Task<Result<string>> CheckAsync(CommentViewer viewer, string? text, CancellationToken token)
    {
        if (!viewer.Enabled) return Failure<string>("comments.unavailable", "Os comentários estão desligados nesta empresa.");
        var tooLong = $"O comentário pode ter até {MaximumLength} caracteres.";
        if (text is { Length: > MaximumLength * 2 }) return Failure<string>("comments.too_long", tooLong);
        var body = ChatTextGuard.Clean(text);
        if (body.Length == 0) return Failure<string>("comments.empty", "Escreva o comentário antes de publicar.");
        if (body.Length > MaximumLength) return Failure<string>("comments.too_long", tooLong);
        if (viewer.Muted)
            return Failure<string>("comments.muted", "Você pode ler os comentários, mas não pode escrever. Fale com a administração da sua empresa.");
        if (!pulse.MayWrite(viewer.User))
            return Failure<string>("comments.too_fast", "Muitos comentários em pouco tempo. Espere um instante e publique de novo.");
        if (ChatTextGuard.Refusal(body, "os comentários não aceitam") is { } refusal)
        {
            await RefusedAsync(viewer, "comment.refused", token);
            return Failure<string>("comments.unsafe", refusal);
        }

        if (ChatWordFilter.Find(body, await pulse.WordsAsync(db, token)) is not null)
        {
            // the attempt is written down; what was typed is not
            await RefusedAsync(viewer, "comment.blocked", token);
            return Failure<string>("comments.word.blocked", "O comentário tem uma palavra que não é permitida. Reescreva e publique de novo.");
        }

        return Result<string>.Success(body);
    }

    /// <summary>Keeps the comment. The same words sent again a moment later give the comment that is already there.</summary>
    /// <param name="answers">It is the moderation answering, which speaks as the company.</param>
    public async Task<VideoCommentEntity> AddAsync(CommentViewer viewer, CommentPlace place, long? parentId, string body, CancellationToken token, bool answers = false)
    {
        var now = clock.GetUtcNow();
        var since = now - SameComment;
        var same = await db.VideoComments.AsNoTracking()
            .Where(item => item.AuthorId == viewer.User && item.TenantId == viewer.Tenant && item.SipatEventId == place.Training &&
                item.VideoReference == place.Video && item.ParentId == parentId && item.Body == body && item.SentAt > since &&
                item.RemovedAt == null && item.HiddenAt == null)
            .OrderByDescending(item => item.Id).FirstOrDefaultAsync(token);
        if (same is not null) return same;
        var row = new VideoCommentEntity
        {
            TenantId = viewer.Tenant,
            SipatEventId = place.Training,
            VideoReference = place.Video,
            VideoTitle = place.Title,
            ParentId = parentId,
            AuthorId = viewer.User,
            FromOperation = viewer.Operation,
            FromCompany = (viewer.Moderates || answers) && !viewer.Operation,
            Body = body,
            SentAt = now
        };
        db.VideoComments.Add(row);
        await db.SaveChangesAsync(token);
        ForgetTotal(row);
        return row;
    }

    /// <summary>
    /// How many comments a video has. Everyone opens the same video in the same week, so a number that had to be counted
    /// is kept for a few seconds, and forgotten the moment one is written, taken away or brought back.
    /// </summary>
    public async Task<int> TotalAsync(CommentViewer viewer, CommentPlace place, IQueryable<VideoCommentEntity> comments, CancellationToken token)
    {
        var key = TotalKey(viewer.Tenant, place.Training, place.Video);
        if (cache.TryGetValue(key, out int kept)) return kept;
        var total = await comments.CountAsync(token);
        cache.Set(key, total, TotalKept);
        return total;
    }

    /// <summary>Said by whatever changes how many comments of a video are in sight.</summary>
    public void ForgetTotal(VideoCommentEntity comment)
    {
        if (comment.ParentId is null) cache.Remove(TotalKey(comment.TenantId, comment.SipatEventId, comment.VideoReference));
    }

    private static string TotalKey(Guid tenant, Guid training, string video) => $"video-comments:{tenant:N}:{training:N}:{video}";

    /// <summary>
    /// Takes a comment out of sight: the author's own, or anyone's for who moderates. Its answers go with it. What was
    /// reported is over when the moderation removes it, never when the author takes their own words back.
    /// </summary>
    /// <param name="moderated">The moderation found it within its reach: it is theirs to take out of sight.</param>
    public async Task<Result<bool>> RemoveAsync(CommentViewer viewer, VideoCommentEntity comment, CancellationToken token, bool moderated = false)
    {
        if (!moderated && !viewer.Moderates && comment.AuthorId != viewer.User)
            return Failure<bool>("comments.forbidden", "Só quem escreveu ou a moderação remove o comentário.");
        if (comment.RemovedAt is not null) return Result<bool>.Success(true);
        var own = comment.AuthorId == viewer.User;
        var now = clock.GetUtcNow();
        comment.RemovedAt = now;
        comment.RemovedBy = viewer.User;
        if (!own) await ResolveReportsAsync(viewer, comment.Id, now, token);
        await WriteAsync(viewer, own ? "comment.removed_by_author" : "comment.removed", comment.Id, token);
        await db.SaveChangesAsync(token);
        ForgetTotal(comment);
        return Result<bool>.Success(true);
    }

    public async Task ResolveReportsAsync(CommentViewer viewer, long commentId, DateTimeOffset now, CancellationToken token)
    {
        foreach (var report in await db.VideoCommentReports.Where(item => item.CommentId == commentId && item.ResolvedAt == null).ToListAsync(token))
        {
            report.ResolvedAt = now;
            report.ResolvedBy = viewer.User;
        }
    }

    /// <summary>The names, pictures and units of who wrote these comments; the operation is never named.</summary>
    public async Task<IReadOnlyDictionary<Guid, CommentAuthor>> AuthorsAsync(IEnumerable<VideoCommentEntity> comments, CancellationToken token)
    {
        var ids = comments.Where(item => !item.FromOperation).Select(item => item.AuthorId).Distinct().ToArray();
        if (ids.Length == 0) return new Dictionary<Guid, CommentAuthor>();
        var people = await db.Users.AsNoTracking().Where(user => ids.Contains(user.Id)).Select(user => new
        {
            user.Id,
            user.DisplayName,
            user.UnitId,
            Picture = db.UserPictures.Where(picture => picture.UserId == user.Id).Select(picture => picture.Version).FirstOrDefault()
        }).ToListAsync(token);
        return people.ToDictionary(person => person.Id, person =>
            new CommentAuthor(person.DisplayName, person.Picture is null ? null : UserPictureEntity.Link(person.Id, person.Picture), person.UnitId));
    }

    /// <summary>The author as everyone reads it.</summary>
    public static CommentAuthor AuthorOf(VideoCommentEntity comment, IReadOnlyDictionary<Guid, CommentAuthor> authors) =>
        comment.FromOperation ? new CommentAuthor(ChatService.OperationName, null, null)
            : authors.GetValueOrDefault(comment.AuthorId) ?? new CommentAuthor("Colaborador", null, null);

    public Task WriteAsync(CommentViewer viewer, string action, long commentId, CancellationToken token) =>
        WriteAsync(viewer, action, "video-comment", commentId.ToString(CultureInfo.InvariantCulture), token);

    public Task WriteAsync(CommentViewer viewer, string action, string subjectType, string subjectId, CancellationToken token) =>
        audit.WriteAsync(new AuditRecord(viewer.User.ToString("D"), new TenantId(viewer.Tenant), action, subjectType, subjectId, clock.GetUtcNow()), token);

    private async Task RefusedAsync(CommentViewer viewer, string action, CancellationToken token)
    {
        await WriteAsync(viewer, action, "user", viewer.User.ToString("D"), token);
        await db.SaveChangesAsync(token);
    }

    public static Result<T> Failure<T>(string code, string message) where T : notnull => Result<T>.Failure(new DomainError(code, message));
}

/// <summary>How long a comment is kept: the same time as the chat's messages.</summary>
public static class CommentRetention
{
    /// <summary>The comments past their time, with their answers, except where one of them is kept as evidence.</summary>
    public static Task<int> PurgeAsync(PlatformDbContext db, DateTimeOffset now, CancellationToken token)
    {
        var limit = now - ChatRetentionWorker.Kept;
        return DeleteAsync(db, db.VideoComments.Where(item => item.SentAt < limit), token);
    }

    /// <summary>The comments and likes of a training that is being deleted; what is kept as evidence stays.</summary>
    public static async Task<int> OfTrainingAsync(PlatformDbContext db, Guid tenantId, Guid trainingId, CancellationToken token) =>
        await DeleteAsync(db, db.VideoComments.Where(item => item.TenantId == tenantId && item.SipatEventId == trainingId), token) +
        await VideoLikeService.OfTrainingAsync(db, tenantId, trainingId, token);

    private static Task<int> DeleteAsync(PlatformDbContext db, IQueryable<VideoCommentEntity> comments, CancellationToken token) =>
        comments.Where(item => item.ParentId == null && item.PreservedAt == null &&
            !db.VideoComments.Any(reply => reply.ParentId == item.Id && reply.PreservedAt != null)).ExecuteDeleteAsync(token);
}
