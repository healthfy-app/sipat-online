using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>Brings a day the company already has to what its training, or its course, has now.</summary>
public sealed class DayRefresh(IPublishedDays days, CourseSnapshots snapshots, TimeProvider clock)
{
    /// <summary>
    /// Once some participant watched or played something in the day, the change goes in around what was done, instead of
    /// replacing everything; in a training that is over, such a day is history and takes no more than extras. False when
    /// nothing changed.
    /// </summary>
    public async Task<bool> RefreshAsync(Guid companyId, Guid trackId, PlatformCourse course, bool over, CancellationToken cancellationToken)
    {
        if (await ReadAsync(companyId, trackId, course, cancellationToken) is not var (day, next)) return false;
        if (!await days.StartedAsync(companyId, day, cancellationToken))
        {
            await days.ChangeAsync(companyId, day, next, DayPlan.Again(day, next), cancellationToken);
            return true;
        }

        if (day.IsAs(next)) return false;
        var work = await WorkAsync(companyId, day, next, cancellationToken);
        return await ChangeAsync(companyId, day, next,
            ExtrasPlan.Of(day, next, work) ?? (over ? null : DayPlan.Around(day, next, work)), cancellationToken);
    }

    /// <summary>Only the extras added or taken out since the course was given reach the day, and only when that is safe.</summary>
    public async Task<bool> BringExtrasAsync(Guid companyId, Guid trackId, PlatformCourse course, CancellationToken cancellationToken)
    {
        if (await ReadAsync(companyId, trackId, course, cancellationToken) is not var (day, next) || day.HasVideosOf(next)) return false;
        var work = await WorkAsync(companyId, day, next, cancellationToken);
        return await ChangeAsync(companyId, day, next, ExtrasPlan.Of(day, next, work), cancellationToken);
    }

    private async Task<(PublishedDay Day, DayContent Next)?> ReadAsync(
        Guid companyId, Guid trackId, PlatformCourse course, CancellationToken cancellationToken)
    {
        var content = await snapshots.CreateSnapshotAsync(course, cancellationToken);
        if (!content.IsSuccess) return null;
        await days.HoldAsync(trackId, cancellationToken);
        if (await days.FindAsync(companyId, trackId, content.Value, cancellationToken) is not { } day) return null;
        // the lessons are made in a revision of nobody's: the day takes the ones it needs of them
        var draft = LearningTrackRevision.CreateDraft(trackId, new TenantId(companyId), 1, clock.GetUtcNow()).Value;
        return (day, DayContent.In(draft, course, content.Value));
    }

    private Task<DayWork> WorkAsync(Guid companyId, PublishedDay day, DayContent next, CancellationToken cancellationToken) =>
        days.WorkAsync(companyId, day, [.. DayPlan.Leaving(day, next).Select(lesson => lesson.Id)], cancellationToken);

    private async Task<bool> ChangeAsync(
        Guid companyId, PublishedDay day, DayContent next, DayChange? change, CancellationToken cancellationToken)
    {
        if (change is null) return false;
        await days.ChangeAsync(companyId, day, next, change, cancellationToken);
        return true;
    }
}
