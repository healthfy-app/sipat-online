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

public sealed class DayTrackRefresh(PlatformDbContext db, CourseSnapshots snapshots, BonusLessonMerge bonus, DayMerge dayMerge, TimeProvider clock)
{
    /// <summary>
    /// Brings a day's track to what the training has now. Once some participant watched or played something in it, the
    /// change goes in around what was done (see <see cref="DayMerge"/>), instead of replacing everything; in a
    /// training that is over, such a day is history and takes no more than extras.
    /// </summary>
    public async Task<bool> RefreshAsync(LearningTrackEntity track, PlatformCourse course, bool over, CancellationToken token)
    {
        if (track.CurrentRevisionId is not Guid revisionId) return false;
        if (await db.LearningProgress.AnyAsync(item => item.TrackId == track.Id, token)
            || await db.LearningActivityOutcomes.AnyAsync(item => item.TenantId == track.TenantId && item.RevisionId == revisionId, token))
            return await bonus.MergeAsync(track, revisionId, course, token)
                || (!over && await dayMerge.MergeAsync(track, revisionId, course, token));

        var snapshot = await snapshots.CreateSnapshotAsync(course, token);
        if (!snapshot.IsSuccess) return false;
        var entity = await db.LearningContentSnapshots.SingleAsync(item => item.RevisionId == revisionId, token);
        var current = await db.LearningLessons.Where(item => item.RevisionId == revisionId).ToListAsync(token);
        var fresh = current.Count == course.Videos.Count
            && current.OrderBy(item => item.Position).Select(item => (item.ProviderAssetReference, item.IsBonus))
                .SequenceEqual(course.Videos.Select(video => (LessonReference.For(video), CourseSnapshots.IsBonus(video))));

        track.Title = course.Title;
        track.Description = course.Description;
        entity.ContentJson = JsonSerializer.Serialize(snapshot.Value, EfLearningEngagementStore.JsonOptions);
        if (fresh) return true;

        var scratch = LearningTrackRevision.CreateDraft(track.Id, new TenantId(track.TenantId), 1, clock.GetUtcNow()).Value;
        foreach (var video in course.Videos)
            scratch.AddLesson(video.Title, null, LessonReference.For(video), video.DurationMilliseconds, CourseSnapshots.IsBonus(video));
        db.LearningLessons.RemoveRange(current);
        db.LearningLessons.AddRange(scratch.Lessons.Select(item => new LearningLessonEntity
        {
            Id = item.Id,
            TenantId = track.TenantId,
            TrackId = track.Id,
            RevisionId = revisionId,
            Title = item.Title,
            Description = item.Description,
            Position = item.Position,
            ProviderAssetReference = item.ProviderAssetReference,
            DurationMilliseconds = item.DurationMilliseconds,
            IsBonus = item.IsBonus
        }));
        return true;
    }
}
