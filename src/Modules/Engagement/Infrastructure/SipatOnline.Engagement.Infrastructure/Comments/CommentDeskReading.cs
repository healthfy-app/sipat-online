using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Comments;
using SipatOnline.Engagement.Application.Comments.Moderation;
using SipatOnline.Engagement.Domain.Comments;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Engagement.Comments;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>The moderation's desk: the comments it reaches, counted and listed by what waits for it, and who it silenced.</summary>
public sealed class CommentDeskReading(PlatformDbContext db, CommentReach reach, CommentDeskFactsReading reading, ITrainingReach trainingReach)
{
    public async Task<CommentDesk> DeskAsync(CommentViewer viewer, CommentDeskFilter filter, CancellationToken cancellationToken)
    {
        var comments = ReadableBy(viewer).Where(item => filter.TrainingId == null || item.SipatEventId == filter.TrainingId);
        var standing = reach.Of(comments, viewer, viewer.Reach.Narrow(filter.Scope)).Standing(db);
        var page = await PageAsync(viewer, filter, Chosen(standing, filter), cancellationToken);
        var facts = await reading.OfAsync(viewer, page, cancellationToken);
        // the trainings there is something to read of: what the filter offers, and the name each comment shows
        var trainings = await TrainingsAsync(cancellationToken);
        var lines = new CommentDeskLines(viewer, page, facts, trainings.ToDictionary(training => training.Id, training => training.Title));
        var counts = await CountsAsync(standing, cancellationToken);
        var company = await db.Tenants.AsNoTracking().Where(item => item.Id == viewer.Tenant).Select(item => new { item.Plan, item.CommentsDisabled }).SingleAsync(cancellationToken);
        return new CommentDesk(!company.CommentsDisabled, viewer.Operation, counts, trainings, lines.All(), page.More, CompanyCapabilities.Of(company.Plan).Comments);
    }

    /// <summary>The comments of the company; for the partner's manager, without the ones taken down or hidden until someone decides.</summary>
    private IQueryable<VideoCommentEntity> ReadableBy(CommentViewer viewer) =>
        db.VideoComments.AsNoTracking().Where(item => !viewer.Partner || (item.RemovedAt == null && item.HiddenAt == null));

    /// <summary>The list asked for, of the ones the desk has, and in it what was searched: words of the comment, of its video, or who wrote it.</summary>
    private IQueryable<VideoCommentEntity> Chosen(IQueryable<CommentStanding> standing, CommentDeskFilter filter)
    {
        var chosen = (filter.View switch
        {
            CommentDeskFilter.Questions => standing.Where(item => item.Waiting),
            CommentDeskFilter.Reported => standing.Where(item => item.Reported),
            CommentDeskFilter.Removed => standing.Where(item => item.Removed),
            _ => standing.Where(item => item.InSight)
        }).Select(item => item.Comment);
        if (string.IsNullOrWhiteSpace(filter.Search)) return chosen;
        var pattern = SearchPattern.Containing(filter.Search);
        return chosen.Where(item => EF.Functions.ILike(item.Body, pattern, SearchPattern.Escape) || EF.Functions.ILike(item.VideoTitle, pattern, SearchPattern.Escape) ||
            db.Users.Any(user => user.Id == item.AuthorId && EF.Functions.ILike(user.DisplayName, pattern, SearchPattern.Escape)));
    }

    private async Task<CommentDeskPage> PageAsync(CommentViewer viewer, CommentDeskFilter filter, IQueryable<VideoCommentEntity> chosen, CancellationToken cancellationToken)
    {
        var rows = await chosen.Where(item => filter.Before == null || item.Id < filter.Before).OrderByDescending(item => item.Id).Take(CommentLimits.ModerationPageSize + 1).ToListAsync(cancellationToken);
        var page = rows.Take(CommentLimits.ModerationPageSize).ToArray();
        // a conversation is read with its answers; a report or a removal is about one comment, and shows what it answered
        var conversation = filter.View is not (CommentDeskFilter.Reported or CommentDeskFilter.Removed);
        var replies = conversation ? await RepliesAsync(viewer, page, cancellationToken) : [];
        return new CommentDeskPage(page, rows.Count > CommentLimits.ModerationPageSize, conversation, replies, await ParentsAsync(viewer, page, cancellationToken));
    }

    private Task<List<VideoCommentEntity>> RepliesAsync(CommentViewer viewer, VideoCommentEntity[] page, CancellationToken cancellationToken)
    {
        var ids = page.Select(item => item.Id).ToArray();
        // the answers of the company are the conversation's too, whoever gave them
        return reach.Reached(db.VideoComments.AsNoTracking(), viewer, withCompany: true).Where(item => item.ParentId != null && ids.Contains(item.ParentId.Value) &&
            item.RemovedAt == null && item.HiddenAt == null).OrderBy(item => item.Id).Take(CommentLimits.ModerationReplies).ToListAsync(cancellationToken);
    }

    private async Task<List<VideoCommentEntity>> ParentsAsync(CommentViewer viewer, VideoCommentEntity[] page, CancellationToken cancellationToken)
    {
        var parentIds = page.Where(item => item.ParentId != null).Select(item => item.ParentId!.Value).Distinct().ToArray();
        return parentIds.Length == 0 ? []
            : await reach.Reached(ReadableBy(viewer), viewer).Where(item => parentIds.Contains(item.Id)).ToListAsync(cancellationToken);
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
        var mine = reach.Reached(ReadableBy(viewer), viewer).Standing(db);
        return new CommentAttention(await mine.CountAsync(item => item.Reported, cancellationToken),
            viewer.Enabled ? await mine.CountAsync(item => item.Waiting, cancellationToken) : 0);
    }

    public async Task<IReadOnlyList<CommentMuted>> MutedAsync(CommentViewer viewer, CancellationToken cancellationToken) =>
        await (from mute in db.ChatMutes.AsNoTracking()
               join user in db.Users.AsNoTracking().Within(viewer.Reach.Narrow(PeopleScope.Everyone)) on mute.UserId equals user.Id
               orderby user.DisplayName
               select new CommentMuted(user.Id, user.DisplayName, mute.MutedAt)).ToListAsync(cancellationToken);
}
