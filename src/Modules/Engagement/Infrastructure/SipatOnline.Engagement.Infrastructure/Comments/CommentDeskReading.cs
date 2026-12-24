using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Application.Comments.Moderation;
using SipatOnline.Engagement.Domain.Comments;
using SipatOnline.Engagement.Domain.Text;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Comments;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>The moderation's desk: the comments it reaches, counted and listed by what waits for it, and who it silenced.</summary>
public sealed class CommentDeskReading(PlatformDbContext db, CommentReach reach, CommentAuthors authors, ITrainingReach trainingReach)
{
    public async Task<CommentDesk> DeskAsync(CommentViewer viewer, CommentDeskFilter filter, CancellationToken cancellationToken)
    {
        var everything = db.VideoComments.AsNoTracking().Where(item => filter.TrainingId == null || item.SipatEventId == filter.TrainingId);
        everything = reach.Of(everything, viewer, viewer.Reach.Narrow(filter.Scope));

        var standing = everything.Standing(db);
        var chosen = (filter.View switch
        {
            CommentDeskFilter.Questions => standing.Where(item => item.Waiting),
            CommentDeskFilter.Reported => standing.Where(item => item.Reported),
            CommentDeskFilter.Removed => standing.Where(item => item.Removed),
            _ => standing.Where(item => item.InSight)
        }).Select(item => item.Comment);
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
        // of the units, only the ones of who is on this page
        var unitIds = names.Values.Select(author => author.UnitId).OfType<Guid>().Distinct().ToArray();
        var units = unitIds.Length == 0 ? [] : await db.CompanyUnits.Where(unit => unitIds.Contains(unit.Id)).NamesAsync(cancellationToken);
        var listedIds = listed.Select(item => item.Id).ToArray();
        var reports = (await db.VideoCommentReports.AsNoTracking().Where(item => listedIds.Contains(item.CommentId) && item.ResolvedAt == null)
            .Select(item => new { item.CommentId, item.Category }).ToListAsync(cancellationToken)).ToLookup(item => item.CommentId, item => item.Category);
        var removerIds = listed.Where(item => item.RemovedBy != null).Select(item => item.RemovedBy!.Value).Distinct().ToArray();
        var removers = removerIds.Length == 0 ? new Dictionary<Guid, string>()
            : await db.Users.AsNoTracking().Where(user => removerIds.Contains(user.Id)).Select(user => new { user.Id, user.DisplayName, user.TenantId })
                .ToDictionaryAsync(user => user.Id, user => SpeakerNames.Of(user.DisplayName, operation: user.TenantId is null), cancellationToken);
        // the trainings there is something to read of: what the filter offers, and the name each comment shows
        var trainings = await TrainingsAsync(cancellationToken);
        var titles = trainings.ToDictionary(training => training.Id, training => training.Title);

        ModeratedComment Shown(VideoCommentEntity item)
        {
            var author = AuthorOf(item);
            var parent = conversation ? null : parents.FirstOrDefault(other => other.Id == item.ParentId);
            return new ModeratedComment(item.Id, Veiled(item) ? Guid.Empty : item.AuthorId, author.Name, author.Picture,
                author.UnitId is { } unit ? units.GetValueOrDefault(unit) : null, item.AuthorId == viewer.User, item.FromOperation, item.FromCompany,
                muted.Contains(item.AuthorId), item.Body, item.SentAt, item.VideoTitle, CommentDeskView.Training(viewer, titles, item.SipatEventId),
                item.RemovedAt is not null, CommentDeskView.RemovedBy(viewer, item.AuthorId, item.RemovedBy, removers),
                item.HiddenAt is not null, item.PreservedAt is not null, reports[item.Id].ToArray(),
                parent is null ? null : new CommentContext(AuthorOf(parent).Name, parent.Body),
                conversation && item.ParentId is null ? replies.Where(reply => reply.ParentId == item.Id).Select(Shown).ToArray() : [],
                CommentDeskView.MayMute(viewer, item.AuthorId, item.FromOperation, muteable.Contains(item.AuthorId)),
                CommentDeskView.MayModerate(viewer, item.AuthorId, item.FromOperation, author.UnitId));
        }

        CommentAuthor Known(VideoCommentEntity item) => CommentAuthor.Of(names.GetValueOrDefault(item.AuthorId), item.FromOperation);

        bool Veiled(VideoCommentEntity item) => CommentDeskView.Veiled(viewer, item.FromCompany, item.AuthorId, Known(item).UnitId);

        CommentAuthor AuthorOf(VideoCommentEntity item) => Veiled(item) ? CommentAuthor.Company : Known(item);

        var counts = await CountsAsync(standing, cancellationToken);
        var company = await db.Tenants.AsNoTracking().Where(item => item.Id == viewer.Tenant).Select(item => new { item.Plan, item.CommentsDisabled }).SingleAsync(cancellationToken);
        return new CommentDesk(!company.CommentsDisabled, viewer.Operation, counts, trainings, page.Select(Shown).ToArray(),
            rows.Count > CommentLimits.ModerationPageSize, CompanyCapabilities.Of(company.Plan).Comments);
    }

    /// <summary>The number of each list, in one reading of the comments.</summary>
    private static async Task<CommentCounts> CountsAsync(IQueryable<CommentStanding> standing, CancellationToken cancellationToken) =>
        await standing.GroupBy(_ => 1).Select(group => new CommentCounts(group.Count(item => item.InSight), group.Count(item => item.Waiting),
            group.Count(item => item.Reported), group.Count(item => item.Removed))).SingleOrDefaultAsync(cancellationToken) ?? new CommentCounts(0, 0, 0, 0);

    private async Task<List<CommentTraining>> TrainingsAsync(CancellationToken cancellationToken)
    {
        var trainings = db.SipatEvents.AsNoTracking().Where(training => db.VideoComments.Any(item => item.SipatEventId == training.Id));
        if (await trainingReach.SeenAsync(cancellationToken) is { } seen)
        {
            var ids = seen.ToArray();
            trainings = trainings.Where(training => ids.Contains(training.Id));
        }

        return await trainings.OrderByDescending(training => training.StartsAt)
            .Select(training => new CommentTraining(training.Id, training.Title)).ToListAsync(cancellationToken);
    }

    public async Task<CommentAttention> AttentionAsync(CommentViewer viewer, CancellationToken cancellationToken)
    {
        var mine = reach.Reached(db.VideoComments.AsNoTracking(), viewer).Standing(db);
        return new CommentAttention(await mine.CountAsync(item => item.Reported, cancellationToken),
            viewer.Enabled ? await mine.CountAsync(item => item.Waiting, cancellationToken) : 0);
    }

    public async Task<IReadOnlyList<CommentMuted>> MutedAsync(CommentViewer viewer, CancellationToken cancellationToken) =>
        await (from mute in db.ChatMutes.AsNoTracking()
               join user in db.Users.AsNoTracking().Within(viewer.Reach.Narrow(PeopleScope.Everyone)) on mute.UserId equals user.Id
               orderby user.DisplayName
               select new CommentMuted(user.Id, user.DisplayName, mute.MutedAt)).ToListAsync(cancellationToken);
}
