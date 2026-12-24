using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Domain.Tracks;
using SipatOnline.Learning.Infrastructure.Tracks;

namespace SipatOnline.Learning.Infrastructure.Distribution;

/// <summary>The days of a company as rows: what a change is worked out from, and the change written over them.</summary>
public sealed class EfPublishedDays(PlatformDbContext db, TimeProvider clock, ILogger<EfPublishedDays> logger) : IPublishedDays
{
    public Task HoldAsync(Guid trackId, CancellationToken cancellationToken) => DayTurn.OfChangeAsync(db, [trackId], cancellationToken);

    public async Task<PublishedDay?> FindAsync(Guid companyId, Guid trackId, LearningContentSnapshot now, CancellationToken cancellationToken)
    {
        var current = await db.LearningTracks.OfCompany(companyId).Where(track => track.Id == trackId)
            .Select(track => track.CurrentRevisionId).SingleAsync(cancellationToken);
        if (current is not { } revisionId) return null;
        var lessons = await Kept(companyId, revisionId).ToArrayAsync(cancellationToken);
        var content = await db.LearningContentSnapshots.OfCompany(companyId).Where(item => item.RevisionId == revisionId)
            .Select(item => item.ContentJson).SingleOrDefaultAsync(cancellationToken);
        var frozen = FrozenContent.Read(content);
        // said here, because what people see is only a day that does not follow its training any more
        if (frozen is null && content is not null)
            logger.LogWarning("The content delivered with the day {TrackId} (revision {RevisionId}) cannot be read", trackId, revisionId);
        return new PublishedDay(trackId, revisionId, lessons, frozen, content == FrozenContent.Write(now));
    }

    public async Task<bool> StartedAsync(Guid companyId, PublishedDay day, CancellationToken cancellationToken) =>
        await db.LearningProgress.OfCompany(companyId).AnyAsync(item => item.TrackId == day.TrackId, cancellationToken)
        || await db.LearningActivityOutcomes.OfCompany(companyId).AnyAsync(item => item.RevisionId == day.RevisionId, cancellationToken);

    public async Task<DayWork> WorkAsync(
        Guid companyId, PublishedDay day, IReadOnlyCollection<Guid> leaving, CancellationToken cancellationToken)
    {
        var watched = leaving.Count == 0 ? [] : await db.LearningProgress.OfCompany(companyId).Where(item => leaving.Contains(item.LessonId))
            .Select(item => item.LessonId).Distinct().ToListAsync(cancellationToken);
        var answered = await db.LearningActivityOutcomes.OfCompany(companyId).Where(item => item.RevisionId == day.RevisionId)
            .Select(item => item.ActivityId).Distinct().ToListAsync(cancellationToken);
        var aside = await FindAsideAsync(companyId, day.TrackId, cancellationToken) is { } revision
            ? await Kept(companyId, revision.Id).ToArrayAsync(cancellationToken) : [];
        return new DayWork(watched.ToHashSet(), answered, aside);
    }

    public async Task ChangeAsync(Guid companyId, PublishedDay day, DayContent next, DayChange change, CancellationToken cancellationToken)
    {
        if (change.Lessons is { } lessons) await PlaceAsync(companyId, day, lessons, cancellationToken);
        var track = await db.LearningTracks.OfCompany(companyId).SingleAsync(item => item.Id == day.TrackId, cancellationToken);
        track.Title = next.Course.Title;
        track.Description = next.Course.Description;
        var content = await db.LearningContentSnapshots.OfCompany(companyId).SingleAsync(item => item.RevisionId == day.RevisionId, cancellationToken);
        content.ContentJson = FrozenContent.Write(next.Content);
        await db.SaveChangesAsync(cancellationToken);

        // an answer is known by its game's place: first every one that moves steps out, then each lands in its new place
        foreach (var (from, _) in change.Answers) await RenameAsync(companyId, day, from, ActivityIds.MovingPrefix + from, cancellationToken);
        foreach (var (from, to) in change.Answers) await RenameAsync(companyId, day, ActivityIds.MovingPrefix + from, to, cancellationToken);
    }

    private async Task PlaceAsync(Guid companyId, PublishedDay day, LessonsChange change, CancellationToken cancellationToken)
    {
        var ids = day.Lessons.Select(lesson => lesson.Id).Union(change.Places.Select(place => place.StaysId).OfType<Guid>()).ToArray();
        var rows = await db.LearningLessons.OfCompany(companyId).Where(lesson => ids.Contains(lesson.Id))
            .ToDictionaryAsync(lesson => lesson.Id, cancellationToken);
        var aside = change.Aside.Count == 0 ? null : await FindAsideAsync(companyId, day.TrackId, cancellationToken) ?? AddAside(companyId, day.TrackId);
        var last = aside is null ? 0 : await db.LearningLessons.OfCompany(companyId).Where(lesson => lesson.RevisionId == aside.Id)
            .MaxAsync(lesson => (int?)lesson.Position, cancellationToken) ?? 0;

        // positions are unique in a revision: while a lesson of the day goes on (in it, or aside), every one parks past both
        // lists first, then lands in its place
        if (change.Removed.Count < day.Lessons.Count)
        {
            var parking = Math.Max(day.Lessons.Select(lesson => lesson.Position).DefaultIfEmpty().Max(), change.Places.Count);
            foreach (var lesson in day.Lessons) rows[lesson.Id].Position = ++parking;
            await db.SaveChangesAsync(cancellationToken);
        }

        db.LearningLessons.RemoveRange(change.Removed.Select(id => rows[id]));
        foreach (var id in change.Aside) (rows[id].RevisionId, rows[id].Position) = (aside!.Id, ++last);
        for (var index = 0; index < change.Places.Count; index++)
        {
            var (staysId, written) = change.Places[index];
            if (staysId is not { } id)
            {
                db.LearningLessons.Add(TrackRows.ToEntity(written!.Lesson, companyId, day.TrackId, day.RevisionId, written.Section));
                continue;
            }

            var row = rows[id];
            (row.RevisionId, row.Position) = (day.RevisionId, index + 1);
            if (written is null) continue;
            row.IsBonus = written.Lesson.IsBonus;
            row.Title = written.Lesson.Title;
            row.Description = written.Lesson.Description;
            row.DurationMilliseconds = written.Lesson.DurationMilliseconds;
            row.SectionTitle = written.Section;
        }
    }

    /// <summary>The lessons of a revision, in order.</summary>
    private IQueryable<PublishedLesson> Kept(Guid companyId, Guid revisionId) =>
        db.LearningLessons.OfCompany(companyId).Where(lesson => lesson.RevisionId == revisionId).OrderBy(lesson => lesson.Position)
            .Select(lesson => new PublishedLesson(lesson.Id, lesson.ProviderAssetReference, lesson.IsBonus, lesson.Position));

    /// <summary>Where the lessons taken out of a day wait with their progress: a revision of the day that nobody is shown.</summary>
    private Task<LearningTrackRevisionEntity?> FindAsideAsync(Guid companyId, Guid trackId, CancellationToken cancellationToken) =>
        db.LearningTrackRevisions.OfCompany(companyId)
            .SingleOrDefaultAsync(item => item.TrackId == trackId && item.RevisionNumber == ActivityIds.AsideRevisionNumber, cancellationToken);

    private LearningTrackRevisionEntity AddAside(Guid companyId, Guid trackId)
    {
        var now = clock.GetUtcNow();
        var aside = new LearningTrackRevisionEntity
        {
            Id = Guid.NewGuid(),
            TrackId = trackId,
            TenantId = companyId,
            RevisionNumber = ActivityIds.AsideRevisionNumber,
            Status = nameof(LearningTrackRevisionStatus.Published),
            CreatedAt = now,
            PublishedAt = now,
        };
        db.LearningTrackRevisions.Add(aside);
        return aside;
    }

    private Task<int> RenameAsync(Guid companyId, PublishedDay day, string from, string to, CancellationToken cancellationToken) =>
        db.LearningActivityOutcomes.OfCompany(companyId).Where(item => item.RevisionId == day.RevisionId && item.ActivityId == from)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.ActivityId, to), cancellationToken);
}
