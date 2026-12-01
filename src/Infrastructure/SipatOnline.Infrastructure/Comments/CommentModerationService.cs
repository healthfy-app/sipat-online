using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Tenancy;

namespace SipatOnline.Infrastructure.Comments;

/// <summary>The comment an answer was given to, for the answer to make sense on its own.</summary>
public sealed record CommentContext(string Author, string Body);

/// <summary>A comment as the moderation sees it: who wrote it, where, and what was done or said about it.</summary>
/// <param name="Reports">What the open reports are about; never who reported.</param>
/// <param name="RemovedBy">Who of the moderation removed it; null when the author took it back.</param>
/// <param name="MayMute">Whoever reads may silence the author, and take their picture down.</param>
/// <param name="MayModerate">Whoever reads may take it down: what a coordinator's company said is there to be read.</param>
public sealed record ModeratedComment(long Id, Guid AuthorId, string Author, string? Picture, string? Unit, bool Mine, bool FromOperation,
    bool FromCompany, bool Muted, string Body, DateTimeOffset SentAt, string Video, string Training, bool Removed, string? RemovedBy,
    bool Hidden, bool Preserved, IReadOnlyList<string> Reports, CommentContext? Parent, IReadOnlyList<ModeratedComment> Replies, bool MayMute = false,
    bool MayModerate = false);

public sealed record CommentCounts(int All, int Questions, int Reported, int Removed);

public sealed record CommentTraining(Guid Id, string Title);

/// <summary>The moderation's list: one page of it, and how many comments there are of each kind.</summary>
/// <param name="InPlan">The company's plan has the comments; without it the participants see none, and the operation still moderates what was written.</param>
public sealed record CommentDesk(bool Enabled, bool Operation, CommentCounts Counts, IReadOnlyList<CommentTraining> Trainings,
    IReadOnlyList<ModeratedComment> Items, bool More, bool InPlan);

/// <summary>What waits for someone of the company: the comments reported and the questions nobody of it answered.</summary>
public sealed record CommentAttention(int Reported, int Questions);

public sealed record CommentSettings(bool Enabled);

public sealed record CommentMuted(Guid UserId, string Name, DateTimeOffset MutedAt);

/// <summary>
/// The comments of a company's videos in one place, for who administers it and for the operation inside it: read,
/// answer, remove, decide the reports, silence who disrespects, and turn the comments on or off. A coordinator does it
/// about what the people of their units wrote, and reads nobody else's words nor names. Every act goes to the audit
/// trail, without what a comment said.
/// </summary>
public sealed class CommentModerationService(PlatformDbContext db, CommentRules rules, Learning.TrainingReach trainingReach, TimeProvider clock)
{
    public const string Questions = "questions", Reported = "reported", Removed = "removed";
    private const int PageSize = 20;
    private const int MaximumReplies = 500;

    public async Task<Result<CommentDesk>> ListAsync(string? view, Guid? trainingId, PeopleScope scope, string? search, long? before, CancellationToken token)
    {
        var found = await ModeratorAsync(token);
        if (!found.IsSuccess) return Result<CommentDesk>.Failure(found.Error);
        var viewer = found.Value;
        var everything = db.VideoComments.AsNoTracking().Where(item => item.TenantId == viewer.Tenant &&
            (trainingId == null || item.SipatEventId == trainingId));
        everything = Of(everything, viewer, viewer.Reach.Narrow(scope));

        var roots = everything.Where(item => item.ParentId == null && item.RemovedAt == null && item.HiddenAt == null);
        var questions = Unanswered(roots);
        var reported = everything.Where(item => db.VideoCommentReports.Any(report => report.CommentId == item.Id && report.ResolvedAt == null));
        var removed = everything.Where(item => item.RemovedAt != null);

        var chosen = view switch { Questions => questions, Reported => reported, Removed => removed, _ => roots };
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim().Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "\\%", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal)}%";
            chosen = chosen.Where(item => EF.Functions.ILike(item.Body, pattern, "\\") || EF.Functions.ILike(item.VideoTitle, pattern, "\\") ||
                db.Users.Any(user => user.Id == item.AuthorId && EF.Functions.ILike(user.DisplayName, pattern, "\\")));
        }

        var rows = await chosen.Where(item => before == null || item.Id < before).OrderByDescending(item => item.Id).Take(PageSize + 1).ToListAsync(token);
        var page = rows.Take(PageSize).ToArray();
        var ids = page.Select(item => item.Id).ToArray();
        // a conversation is read with its answers; a report or a removal is about one comment, and shows what it answered
        var conversation = view is not (Reported or Removed);
        var replies = !conversation ? []
            // the answers of the company are the conversation's too, whoever gave them
            : await Reached(db.VideoComments.AsNoTracking(), viewer, withCompany: true).Where(item => item.ParentId != null && ids.Contains(item.ParentId.Value) &&
                item.RemovedAt == null && item.HiddenAt == null).OrderBy(item => item.Id).Take(MaximumReplies).ToListAsync(token);
        var parentIds = page.Where(item => item.ParentId != null).Select(item => item.ParentId!.Value).Distinct().ToArray();
        var parents = parentIds.Length == 0 ? []
            : await Reached(db.VideoComments.AsNoTracking(), viewer).Where(item => parentIds.Contains(item.Id)).ToListAsync(token);

        var listed = page.Concat(replies).ToArray();
        var authors = await rules.AuthorsAsync(listed.Concat(parents), token);
        var authorIds = listed.Select(item => item.AuthorId).Distinct().ToArray();
        var muteable = await CompanyLevels.ModeratedAsync(db, viewer.Tenant, viewer.Reach, authorIds, token);
        var muted = (await db.ChatMutes.AsNoTracking().Where(item => item.TenantId == viewer.Tenant && authorIds.Contains(item.UserId))
            .Select(item => item.UserId).ToListAsync(token)).ToHashSet();
        var units = await db.CompanyUnits.AsNoTracking().Where(unit => unit.TenantId == viewer.Tenant).ToDictionaryAsync(unit => unit.Id, unit => unit.Name, token);
        var listedIds = listed.Select(item => item.Id).ToArray();
        var reports = (await db.VideoCommentReports.AsNoTracking().Where(item => listedIds.Contains(item.CommentId) && item.ResolvedAt == null)
            .Select(item => new { item.CommentId, item.Category }).ToListAsync(token)).ToLookup(item => item.CommentId, item => item.Category);
        var removerIds = listed.Where(item => item.RemovedBy != null).Select(item => item.RemovedBy!.Value).Distinct().ToArray();
        var removers = removerIds.Length == 0 ? new Dictionary<Guid, string>()
            : await db.Users.AsNoTracking().Where(user => removerIds.Contains(user.Id))
                .ToDictionaryAsync(user => user.Id, user => user.TenantId == null ? ChatService.OperationName : user.DisplayName, token);
        // the trainings there is something to read of: what the filter offers, and the name each comment shows
        var trainings = await (await trainingReach.VisibleAsync(db.SipatEvents.AsNoTracking().Where(training => training.TenantId == viewer.Tenant &&
                db.VideoComments.Any(item => item.TenantId == viewer.Tenant && item.SipatEventId == training.Id)), token))
            .OrderByDescending(training => training.StartsAt).Select(training => new CommentTraining(training.Id, training.Title)).ToListAsync(token);
        var titles = trainings.ToDictionary(training => training.Id, training => training.Title);

        ModeratedComment Shown(VideoCommentEntity item)
        {
            var author = AuthorOf(item);
            var parent = conversation ? null : parents.FirstOrDefault(other => other.Id == item.ParentId);
            return new ModeratedComment(item.Id, Veiled(item) ? Guid.Empty : item.AuthorId, author.Name, author.Picture,
                author.UnitId is { } unit ? units.GetValueOrDefault(unit) : null, item.AuthorId == viewer.User, item.FromOperation, item.FromCompany,
                muted.Contains(item.AuthorId), item.Body, item.SentAt, item.VideoTitle, titles.GetValueOrDefault(item.SipatEventId, viewer.Reach.WholeCompany ? "Treinamento excluído" : "Outro treinamento"),
                item.RemovedAt is not null, item.RemovedBy is not { } by || by == item.AuthorId ? null
                    : viewer.Reach.WholeCompany || by == viewer.User ? removers.GetValueOrDefault(by, "alguém da moderação") : "alguém da moderação",
                item.HiddenAt is not null, item.PreservedAt is not null, reports[item.Id].ToArray(),
                parent is null ? null : new CommentContext(AuthorOf(parent).Name, parent.Body),
                conversation && item.ParentId is null ? replies.Where(reply => reply.ParentId == item.Id).Select(Shown).ToArray() : [],
                item.AuthorId != viewer.User && !item.FromOperation && muteable.Contains(item.AuthorId),
                viewer.Reach.WholeCompany || item.AuthorId == viewer.User || (!item.FromOperation && viewer.Reach.Covers(author.UnitId)));
        }

        // who answered as the company, and is not of the units of who reads, is the company
        bool Veiled(VideoCommentEntity item) =>
            item.FromCompany && item.AuthorId != viewer.User && !viewer.Reach.Covers(CommentRules.AuthorOf(item, authors).UnitId);

        CommentAuthor AuthorOf(VideoCommentEntity item) =>
            Veiled(item) ? new CommentAuthor("Administração", null, null) : CommentRules.AuthorOf(item, authors);

        var counts = new CommentCounts(await roots.CountAsync(token), await questions.CountAsync(token), await reported.CountAsync(token),
            await removed.CountAsync(token));
        var company = await db.Tenants.AsNoTracking().Where(item => item.Id == viewer.Tenant).Select(item => new { item.Plan, item.CommentsDisabled }).SingleAsync(token);
        return Result<CommentDesk>.Success(new CommentDesk(!company.CommentsDisabled, viewer.Operation, counts, trainings, page.Select(Shown).ToArray(),
            rows.Count > PageSize, CompanyCapabilities.Of(company.Plan).Comments));
    }

    public async Task<Result<CommentAttention>> AttentionAsync(CancellationToken token)
    {
        var found = await ModeratorAsync(token);
        if (!found.IsSuccess) return Result<CommentAttention>.Failure(found.Error);
        var viewer = found.Value;
        var mine = Reached(db.VideoComments.AsNoTracking().Where(item => item.TenantId == viewer.Tenant), viewer);
        var roots = mine.Where(item => item.ParentId == null && item.RemovedAt == null && item.HiddenAt == null);
        return Result<CommentAttention>.Success(new CommentAttention(
            await mine.CountAsync(item => db.VideoCommentReports.Any(report => report.CommentId == item.Id && report.ResolvedAt == null), token),
            viewer.Enabled ? await Unanswered(roots).CountAsync(token) : 0));
    }

    /// <summary>Answers a comment where the participants read it, as the company (or as the operation's team).</summary>
    public async Task<Result<ModeratedComment>> ReplyAsync(long commentId, string? text, CancellationToken token)
    {
        var found = await ModeratorAsync(token);
        if (!found.IsSuccess) return Result<ModeratedComment>.Failure(found.Error);
        var viewer = found.Value;
        var parent = await Reached(db.VideoComments.AsNoTracking(), viewer).SingleOrDefaultAsync(item => item.Id == commentId && item.TenantId == viewer.Tenant &&
            item.RemovedAt == null && item.HiddenAt == null, token);
        if (parent is null) return NotFound<ModeratedComment>();
        var body = await rules.CheckAsync(viewer, text, token);
        if (!body.IsSuccess) return Result<ModeratedComment>.Failure(body.Error);
        var row = await rules.AddAsync(viewer, new CommentPlace(parent.SipatEventId, parent.VideoReference, parent.VideoTitle),
            parent.ParentId ?? parent.Id, body.Value, token, answers: true);
        return Result<ModeratedComment>.Success(new ModeratedComment(row.Id, row.AuthorId, viewer.Name, viewer.Picture, null, true,
            row.FromOperation, row.FromCompany, false, row.Body, row.SentAt, row.VideoTitle, string.Empty, false, null, false, false, [], null, [], MayModerate: true));
    }

    public async Task<Result<bool>> RemoveAsync(long commentId, CancellationToken token)
    {
        var found = await FindAsync(commentId, token);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        var (viewer, comment) = found.Value;
        return await rules.RemoveAsync(viewer, comment, token, moderated: true);
    }

    /// <summary>The moderation looked at what was reported and left the comment: it is back in sight, and the reports are over.</summary>
    public async Task<Result<bool>> KeepAsync(long commentId, CancellationToken token)
    {
        var found = await FindAsync(commentId, token);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        var (viewer, comment) = found.Value;
        if (comment.AuthorId == viewer.User)
            return CommentRules.Failure<bool>("comments.forbidden", "A denúncia é sobre um comentário seu: outra pessoa da moderação ou a operação decide.");
        await rules.ResolveReportsAsync(viewer, commentId, clock.GetUtcNow(), token);
        comment.HiddenAt = null;
        // what the author took back stays kept as evidence; what is fine is no evidence of anything
        if (comment.RemovedAt is null) comment.PreservedAt = null;
        await rules.WriteAsync(viewer, "comment.kept", commentId, token);
        await db.SaveChangesAsync(token);
        rules.ForgetTotal(comment);
        return Result<bool>.Success(true);
    }

    /// <summary>The case is over: the comment goes back to the normal time and is then deleted. Only the operation says it.</summary>
    public async Task<Result<bool>> ReleaseAsync(long commentId, CancellationToken token)
    {
        var found = await FindAsync(commentId, token);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        var (viewer, comment) = found.Value;
        if (!viewer.Operation) return CommentRules.Failure<bool>("comments.forbidden", "Somente a operação encerra a preservação.");
        comment.PreservedAt = null;
        await rules.WriteAsync(viewer, "comment.released", commentId, token);
        await db.SaveChangesAsync(token);
        return Result<bool>.Success(true);
    }

    public async Task<Result<IReadOnlyList<CommentMuted>>> MutedAsync(CancellationToken token)
    {
        var found = await ModeratorAsync(token);
        if (!found.IsSuccess) return Result<IReadOnlyList<CommentMuted>>.Failure(found.Error);
        var tenant = found.Value.Tenant;
        var reached = found.Value.Reach.Narrow(PeopleScope.Everyone);
        return Result<IReadOnlyList<CommentMuted>>.Success(await (from mute in db.ChatMutes.AsNoTracking()
                                                                  join user in db.Users.AsNoTracking().Within(reached) on mute.UserId equals user.Id
                                                                  where mute.TenantId == tenant
                                                                  orderby user.DisplayName
                                                                  select new CommentMuted(user.Id, user.DisplayName, mute.MutedAt)).ToListAsync(token));
    }

    /// <summary>A silenced person reads, and writes neither comments nor in the chat: it is one list for both.</summary>
    public async Task<Result<bool>> MuteAsync(Guid userId, bool muted, CancellationToken token)
    {
        var found = await ModeratorAsync(token);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        var viewer = found.Value;
        if (userId == viewer.User) return CommentRules.Failure<bool>("comments.forbidden", "Você não pode silenciar a si mesmo.");
        if (!await CompanyLevels.MayModerateAsync(db, viewer.Tenant, viewer.Reach, userId, token))
            return CommentRules.Failure<bool>("comments.not_found", "A pessoa não foi encontrada nesta empresa.");
        var row = await db.ChatMutes.SingleOrDefaultAsync(item => item.TenantId == viewer.Tenant && item.UserId == userId, token);
        if (muted == (row is not null)) return Result<bool>.Success(true);
        if (muted)
            db.ChatMutes.Add(new ChatMuteEntity { TenantId = viewer.Tenant, UserId = userId, MutedBy = viewer.User, MutedAt = clock.GetUtcNow(), Reason = "Silenciado a partir de um comentário" });
        else db.ChatMutes.Remove(row!);
        await rules.WriteAsync(viewer, muted ? "chat.person.muted" : "chat.person.unmuted", "user", userId.ToString("D"), token);
        await db.SaveChangesAsync(token);
        return Result<bool>.Success(true);
    }

    public async Task<Result<CommentSettings>> SaveSettingsAsync(CommentSettings settings, CancellationToken token)
    {
        var found = await ModeratorAsync(token);
        if (!found.IsSuccess) return Result<CommentSettings>.Failure(found.Error);
        var viewer = found.Value;
        if (!viewer.Moderates) return CommentRules.Failure<CommentSettings>("comments.forbidden", "Só o administrador liga e desliga os comentários.");
        var company = await db.Tenants.SingleAsync(item => item.Id == viewer.Tenant, token);
        if (company.CommentsDisabled == settings.Enabled)
        {
            company.CommentsDisabled = !settings.Enabled;
            await rules.WriteAsync(viewer, settings.Enabled ? "comments.enabled" : "comments.disabled", "tenant", viewer.Tenant.ToString("D"), token);
            await db.SaveChangesAsync(token);
        }

        return Result<CommentSettings>.Success(new CommentSettings(!company.CommentsDisabled));
    }

    /// <summary>The questions of the participants that nobody of the company, nor the operation, answered yet.</summary>
    private IQueryable<VideoCommentEntity> Unanswered(IQueryable<VideoCommentEntity> roots) =>
        roots.Where(item => !item.FromCompany && !item.FromOperation && item.Body.Contains("?") &&
            !db.VideoComments.Any(reply => reply.ParentId == item.Id && (reply.FromCompany || reply.FromOperation) && reply.RemovedAt == null));

    private sealed record Found(CommentViewer Viewer, VideoCommentEntity Comment);

    private async Task<Result<Found>> FindAsync(long commentId, CancellationToken token)
    {
        var moderator = await ModeratorAsync(token);
        if (!moderator.IsSuccess) return Result<Found>.Failure(moderator.Error);
        var viewer = moderator.Value;
        var comment = await Reached(db.VideoComments, viewer).SingleOrDefaultAsync(item => item.Id == commentId && item.TenantId == viewer.Tenant, token)
            // what they wrote themselves, also when the unit they work in is not one they coordinate
            ?? await db.VideoComments.SingleOrDefaultAsync(item => item.Id == commentId && item.TenantId == viewer.Tenant && item.AuthorId == viewer.User, token);
        return comment is null ? NotFound<Found>() : Result<Found>.Success(new Found(viewer, comment));
    }

    private async Task<Result<CommentViewer>> ModeratorAsync(CancellationToken token)
    {
        var found = await rules.ViewerAsync(token);
        if (!found.IsSuccess) return found;
        return found.Value.Reach.Manages ? found
            : CommentRules.Failure<CommentViewer>("comments.forbidden", "Só a administração da empresa modera os comentários.");
    }

    /// <summary>The comments of the people the moderation reaches; <paramref name="withCompany"/>: with what the company itself said.</summary>
    private IQueryable<VideoCommentEntity> Reached(IQueryable<VideoCommentEntity> comments, CommentViewer viewer, bool withCompany = false)
    {
        var reached = viewer.Reach.Narrow(PeopleScope.Everyone);
        return withCompany && !reached.IsEveryone
            ? comments.Where(item => item.FromCompany || item.FromOperation || Authors(viewer, reached).Contains(item.AuthorId))
            : Of(comments, viewer, reached);
    }

    private IQueryable<VideoCommentEntity> Of(IQueryable<VideoCommentEntity> comments, CommentViewer viewer, PeopleScope scope)
    {
        if (scope.IsEveryone) return comments;
        var authors = Authors(viewer, scope);
        return comments.Where(item => authors.Contains(item.AuthorId));
    }

    private IQueryable<Guid> Authors(CommentViewer viewer, PeopleScope scope) =>
        db.Users.Where(user => user.TenantId == viewer.Tenant).Within(scope).Select(user => user.Id);

    private static Result<T> NotFound<T>() where T : notnull =>
        CommentRules.Failure<T>("comments.not_found", "O comentário não foi encontrado.");
}
