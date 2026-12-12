using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Domain.Comments;
using SipatOnline.Engagement.Domain.Text;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Learning;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>The moderation's desk: the comments it reaches, counted and listed by what waits for it, and who it silenced.</summary>
public sealed class CommentDeskReading(PlatformDbContext db, CommentReach reach, CommentAuthors authors, TrainingReach trainingReach)
{
    public async Task<CommentDesk> DeskAsync(CommentViewer viewer, CommentDeskFilter filter, CancellationToken cancellationToken)
    {
        var everything = db.VideoComments.AsNoTracking().Where(item => filter.TrainingId == null || item.SipatEventId == filter.TrainingId);
        everything = reach.Of(everything, viewer, viewer.Reach.Narrow(filter.Scope));

        var roots = everything.Where(item => item.ParentId == null && item.RemovedAt == null && item.HiddenAt == null);
        var questions = Unanswered(roots);
        var reported = everything.Where(item => db.VideoCommentReports.Any(report => report.CommentId == item.Id && report.ResolvedAt == null));
        var removed = everything.Where(item => item.RemovedAt != null);

        var chosen = filter.View switch { CommentDeskFilter.Questions => questions, CommentDeskFilter.Reported => reported, CommentDeskFilter.Removed => removed, _ => roots };
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = $"%{filter.Search.Trim().Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "\\%", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal)}%";
            chosen = chosen.Where(item => EF.Functions.ILike(item.Body, pattern, "\\") || EF.Functions.ILike(item.VideoTitle, pattern, "\\") ||
                db.Users.Any(user => user.Id == item.AuthorId && EF.Functions.ILike(user.DisplayName, pattern, "\\")));
        }

        var rows = await chosen.Where(item => filter.Before == null || item.Id < filter.Before).OrderByDescending(item => item.Id).Take(CommentLimits.ModerationPageSize + 1).ToListAsync(cancellationToken);
        var page = rows.Take(CommentLimits.ModerationPageSize).ToArray();
        var ids = page.Select(item => item.Id).ToArray();
        // a conversation is read with its answers; a report or a removal is about one comment, and shows what it answered
        var conversation = filter.View is not (CommentDeskFilter.Reported or CommentDeskFilter.Removed);
        var replies = !conversation ? []
            // the answers of the company are the conversation's too, whoever gave them
            : await reach.Reached(db.VideoComments.AsNoTracking(), viewer, withCompany: true).Where(item => item.ParentId != null && ids.Contains(item.ParentId.Value) &&
                item.RemovedAt == null && item.HiddenAt == null).OrderBy(item => item.Id).Take(CommentLimits.ModerationReplies).ToListAsync(cancellationToken);
        var parentIds = page.Where(item => item.ParentId != null).Select(item => item.ParentId!.Value).Distinct().ToArray();
        var parents = parentIds.Length == 0 ? []
            : await reach.Reached(db.VideoComments.AsNoTracking(), viewer).Where(item => parentIds.Contains(item.Id)).ToListAsync(cancellationToken);

        var listed = page.Concat(replies).ToArray();
        var names = await authors.OfAsync(listed.Concat(parents), cancellationToken);
        var authorIds = listed.Select(item => item.AuthorId).Distinct().ToArray();
        var muteable = await CompanyLevels.ModeratedAsync(db, viewer.Tenant, viewer.Reach, authorIds, cancellationToken);
        var muted = (await db.ChatMutes.AsNoTracking().Where(item => authorIds.Contains(item.UserId))
            .Select(item => item.UserId).ToListAsync(cancellationToken)).ToHashSet();
        var units = await db.CompanyUnits.AsNoTracking().ToDictionaryAsync(unit => unit.Id, unit => unit.Name, cancellationToken);
        var listedIds = listed.Select(item => item.Id).ToArray();
        var reports = (await db.VideoCommentReports.AsNoTracking().Where(item => listedIds.Contains(item.CommentId) && item.ResolvedAt == null)
            .Select(item => new { item.CommentId, item.Category }).ToListAsync(cancellationToken)).ToLookup(item => item.CommentId, item => item.Category);
        var removerIds = listed.Where(item => item.RemovedBy != null).Select(item => item.RemovedBy!.Value).Distinct().ToArray();
        var removers = removerIds.Length == 0 ? new Dictionary<Guid, string>()
            : await db.Users.AsNoTracking().Where(user => removerIds.Contains(user.Id))
                .ToDictionaryAsync(user => user.Id, user => user.TenantId == null ? SpeakerNames.Operation : user.DisplayName, cancellationToken);
        // the trainings there is something to read of: what the filter offers, and the name each comment shows
        var trainings = await (await trainingReach.VisibleAsync(db.SipatEvents.AsNoTracking().Where(training =>
                db.VideoComments.Any(item => item.SipatEventId == training.Id)), cancellationToken))
            .OrderByDescending(training => training.StartsAt).Select(training => new CommentTraining(training.Id, training.Title)).ToListAsync(cancellationToken);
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
            item.FromCompany && item.AuthorId != viewer.User && !viewer.Reach.Covers(CommentAuthors.Of(item, names).UnitId);

        CommentAuthor AuthorOf(VideoCommentEntity item) =>
            Veiled(item) ? new CommentAuthor(SpeakerNames.Company, null, null) : CommentAuthors.Of(item, names);

        var counts = new CommentCounts(await roots.CountAsync(cancellationToken), await questions.CountAsync(cancellationToken), await reported.CountAsync(cancellationToken),
            await removed.CountAsync(cancellationToken));
        var company = await db.Tenants.AsNoTracking().Where(item => item.Id == viewer.Tenant).Select(item => new { item.Plan, item.CommentsDisabled }).SingleAsync(cancellationToken);
        return new CommentDesk(!company.CommentsDisabled, viewer.Operation, counts, trainings, page.Select(Shown).ToArray(),
            rows.Count > CommentLimits.ModerationPageSize, CompanyCapabilities.Of(company.Plan).Comments);
    }

    public async Task<CommentAttention> AttentionAsync(CommentViewer viewer, CancellationToken cancellationToken)
    {
        var mine = reach.Reached(db.VideoComments.AsNoTracking(), viewer);
        var roots = mine.Where(item => item.ParentId == null && item.RemovedAt == null && item.HiddenAt == null);
        return new CommentAttention(
            await mine.CountAsync(item => db.VideoCommentReports.Any(report => report.CommentId == item.Id && report.ResolvedAt == null), cancellationToken),
            viewer.Enabled ? await Unanswered(roots).CountAsync(cancellationToken) : 0);
    }

    public async Task<IReadOnlyList<CommentMuted>> MutedAsync(CommentViewer viewer, CancellationToken cancellationToken) =>
        await (from mute in db.ChatMutes.AsNoTracking()
               join user in db.Users.AsNoTracking().Within(viewer.Reach.Narrow(PeopleScope.Everyone)) on mute.UserId equals user.Id
               orderby user.DisplayName
               select new CommentMuted(user.Id, user.DisplayName, mute.MutedAt)).ToListAsync(cancellationToken);

    /// <summary>The questions of the participants that nobody of the company, nor the operation, answered yet.</summary>
    private IQueryable<VideoCommentEntity> Unanswered(IQueryable<VideoCommentEntity> roots) =>
        roots.Where(item => !item.FromCompany && !item.FromOperation && item.Body.Contains("?") &&
            !db.VideoComments.Any(reply => reply.ParentId == item.Id && (reply.FromCompany || reply.FromOperation) && reply.RemovedAt == null));
}
