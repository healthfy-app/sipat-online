using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Assignments;
using SipatOnline.Learning.Domain.Tracks;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Infrastructure.Learning;

public sealed class DayMerge(PlatformDbContext db, CourseSnapshots snapshots, TimeProvider clock)
{
    /// <summary>
    /// Brings a day people already started to what the training has now: videos and games added, moved or taken out.
    /// Nothing anyone did is lost. A video that stays keeps its row (progress, completion); one taken out with progress
    /// leaves the day with that progress kept, and has it back if it returns; the answers follow their game to its new
    /// place, and those of a game taken out are kept aside. False when there is nothing to change.
    /// </summary>
    public async Task<bool> MergeAsync(LearningTrackEntity track, Guid revisionId, PlatformCourse course, CancellationToken token)
    {
        var tenantId = track.TenantId;
        var next = course.Videos;
        var nextReferences = next.Select(LessonReference.For).ToArray();
        var old = (await db.LearningLessons.OfCompany(tenantId).Where(item => item.RevisionId == revisionId).ToListAsync(token))
            .OrderBy(item => item.Position).ToList();
        var oldReferences = old.Select(item => item.ProviderAssetReference).ToArray();
        // lessons are told apart by what they play: the same thing twice in a day cannot be followed
        if (oldReferences.Distinct().Count() != old.Count || nextReferences.Distinct().Count() != next.Count) return false;

        var snapshot = await snapshots.CreateSnapshotAsync(course, token);
        if (!snapshot.IsSuccess) return false;
        var stored = await db.LearningContentSnapshots.SingleOrDefaultAsync(item => item.TenantId == tenantId && item.RevisionId == revisionId, token);
        if (stored is null) return false;
        var previous = JsonSerializer.Deserialize<LearningContentSnapshot>(stored.ContentJson, EfLearningEngagementStore.JsonOptions);
        if (previous?.Placements is null || previous.Videos is null || previous.Videos.Any(item => item?.Checkpoints is null)) return false;

        var content = JsonSerializer.Serialize(snapshot.Value, EfLearningEngagementStore.JsonOptions);
        var sameVideos = oldReferences.SequenceEqual(nextReferences)
            && old.Select(item => item.IsBonus).SequenceEqual(next.Select(CourseSnapshots.IsBonus));
        if (sameVideos && stored.ContentJson == content) return false;

        // what a new video needs to become a lesson is checked before anything is touched
        var scratch = LearningTrackRevision.CreateDraft(track.Id, new TenantId(tenantId), 1, clock.GetUtcNow()).Value;
        foreach (var video in next)
            if (!scratch.AddLesson(video.Title, null, LessonReference.For(video), video.DurationMilliseconds, CourseSnapshots.IsBonus(video)).IsSuccess) return false;

        await using var transaction = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(token) : null;
        if (!sameVideos) await MergeLessonsAsync(track, revisionId, course, old, scratch.Lessons, token);

        var answered = await db.LearningActivityOutcomes.AsNoTracking()
            .OfCompany(tenantId).Where(item => item.RevisionId == revisionId)
            .Select(item => item.ActivityId).Distinct().ToListAsync(token);
        var moves = ActivityIds.ActivityMoves(previous, oldReferences, snapshot.Value, nextReferences, answered);
        track.Title = course.Title;
        track.Description = course.Description;
        stored.ContentJson = content;
        await db.SaveChangesAsync(token);

        // an answer is known by its game's place: first every one that moves steps out, then each lands in its new place
        foreach (var (from, _) in moves) await RenameActivityAsync(tenantId, revisionId, from, ActivityIds.MovingPrefix + from, token);
        foreach (var (from, to) in moves) await RenameActivityAsync(tenantId, revisionId, ActivityIds.MovingPrefix + from, to, token);

        if (transaction is not null) await transaction.CommitAsync(token);
        return true;
    }

    /// <summary>The lessons of a day people already started, as the training has its videos now.</summary>
    private async Task MergeLessonsAsync(LearningTrackEntity track, Guid revisionId, PlatformCourse course, List<LearningLessonEntity> old,
        IReadOnlyList<LearningLesson> fresh, CancellationToken token)
    {
        var tenantId = track.TenantId;
        var wanted = fresh.Select(item => item.ProviderAssetReference).ToHashSet();
        var leaving = old.Where(item => !wanted.Contains(item.ProviderAssetReference)).ToArray();
        var leavingIds = leaving.Select(item => item.Id).ToArray();
        var watched = (await db.LearningProgress.AsNoTracking().OfCompany(tenantId).Where(item => leavingIds.Contains(item.LessonId))
            .Select(item => item.LessonId).Distinct().ToListAsync(token)).ToHashSet();
        // the lessons that left this day with progress: one whose video comes back takes its place again, progress and all
        var aside = await db.LearningTrackRevisions.SingleOrDefaultAsync(item =>
            item.TenantId == tenantId && item.TrackId == track.Id && item.RevisionNumber == ActivityIds.AsideRevisionNumber, token);
        if (aside is null && watched.Count > 0)
        {
            aside = new LearningTrackRevisionEntity
            {
                Id = Guid.NewGuid(),
                TrackId = track.Id,
                TenantId = tenantId,
                RevisionNumber = ActivityIds.AsideRevisionNumber,
                Status = nameof(LearningTrackRevisionStatus.Published),
                CreatedAt = clock.GetUtcNow(),
                PublishedAt = clock.GetUtcNow()
            };
            db.LearningTrackRevisions.Add(aside);
        }
        var asideId = aside?.Id;
        var waiting = asideId is null ? []
            : await db.LearningLessons.OfCompany(tenantId).Where(item => item.RevisionId == asideId).ToListAsync(token);

        // positions are unique per revision: first everything parks past both lists, then lands in its place
        var parking = Math.Max(old.Select(item => item.Position).DefaultIfEmpty(0).Max(), fresh.Count);
        for (var index = 0; index < old.Count; index++) old[index].Position = parking + index + 1;
        await db.SaveChangesAsync(token);

        var asidePosition = waiting.Select(item => item.Position).DefaultIfEmpty(0).Max();
        foreach (var lesson in leaving)
        {
            if (watched.Contains(lesson.Id))
            {
                lesson.RevisionId = asideId!.Value;
                lesson.Position = ++asidePosition;
            }
            else db.LearningLessons.Remove(lesson);
        }

        var sections = CourseSnapshots.SectionTitles(course);
        var kept = old.Except(leaving).Concat(waiting.Where(item => wanted.Contains(item.ProviderAssetReference)))
            .GroupBy(item => item.ProviderAssetReference).ToDictionary(group => group.Key, group => group.First());
        for (var index = 0; index < fresh.Count; index++)
        {
            var section = sections.GetValueOrDefault(course.Videos[index].Id);
            if (kept.TryGetValue(fresh[index].ProviderAssetReference, out var lesson))
            {
                lesson.RevisionId = revisionId;
                lesson.Position = index + 1;
                // what was watched was measured against the length the lesson has: only an extra, never measured, changes it
                if (!lesson.IsBonus) continue;
                lesson.IsBonus = fresh[index].IsBonus;
                lesson.Title = fresh[index].Title;
                lesson.DurationMilliseconds = fresh[index].DurationMilliseconds;
                lesson.SectionTitle = section;
                continue;
            }
            db.LearningLessons.Add(new LearningLessonEntity
            {
                Id = fresh[index].Id,
                TenantId = tenantId,
                TrackId = track.Id,
                RevisionId = revisionId,
                Title = fresh[index].Title,
                Description = fresh[index].Description,
                Position = index + 1,
                ProviderAssetReference = fresh[index].ProviderAssetReference,
                DurationMilliseconds = fresh[index].DurationMilliseconds,
                IsBonus = fresh[index].IsBonus,
                SectionTitle = section
            });
        }
        await db.SaveChangesAsync(token);
    }

    private Task<int> RenameActivityAsync(Guid tenantId, Guid revisionId, string from, string to, CancellationToken token) =>
        db.LearningActivityOutcomes
            .OfCompany(tenantId).Where(item => item.RevisionId == revisionId && item.ActivityId == from)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.ActivityId, to), token);
}
