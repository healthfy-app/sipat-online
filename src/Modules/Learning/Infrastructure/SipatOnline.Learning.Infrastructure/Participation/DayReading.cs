using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Participation;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Infrastructure.Participation;

/// <summary>
/// Reads days whole, in a fixed number of queries however many they are. Which days are shown, and to whom, is of who asks
/// for them.
/// </summary>
public sealed class DayReading(PlatformDbContext db)
{
    /// <param name="trackIds">The days, in the order they are given back. One with nothing published to show is left out.</param>
    /// <param name="participantId">Whose progress comes along; null for nobody's.</param>
    public async Task<IReadOnlyList<DeliveredDay>> ReadAsync(
        TenantId tenantId, IReadOnlyList<Guid> trackIds, Guid? participantId, CancellationToken token)
    {
        if (trackIds.Count == 0) return [];

        var company = tenantId.Value;
        var distinct = trackIds.Distinct().ToArray();
        var tracks = await db.LearningTracks.AsNoTracking().OfCompany(company).Where(track => distinct.Contains(track.Id))
            .ToDictionaryAsync(track => track.Id, token);
        var revisions = await PublishedAsync(company, tracks.Values, token);
        if (revisions.Count == 0) return [];

        var lessons = await LessonsAsync(company, participantId, revisions.Keys.ToArray(), token);
        var trainings = await TrainingsAsync(company, tracks.Values, token);

        var days = new List<DeliveredDay>(trackIds.Count);
        foreach (var trackId in trackIds)
        {
            // only a published revision, and of the day itself, is shown
            if (!tracks.TryGetValue(trackId, out var track) ||
                track.CurrentRevisionId is not { } revisionId ||
                !revisions.TryGetValue(revisionId, out var revision) ||
                revision.TrackId != trackId)
            {
                continue;
            }

            days.Add(new DeliveredDay(tenantId, track.Id, track.SipatEventId, track.Title, track.Description, revisionId, revision.RevisionNumber,
                new DayPlace(track.DayTitle, track.DayPosition, track.CoursePosition, track.DayDate, track.OpensOn),
                trainings.GetValueOrDefault(track.SipatEventId),
                lessons[revisionId].ToArray()));
        }

        return days;
    }

    private async Task<Dictionary<Guid, LearningTrackRevisionEntity>> PublishedAsync(
        Guid company, IEnumerable<LearningTrackEntity> tracks, CancellationToken token)
    {
        var current = tracks.Select(track => track.CurrentRevisionId).OfType<Guid>().Distinct().ToArray();
        return current.Length == 0 ? [] : await db.LearningTrackRevisions.AsNoTracking().OfCompany(company)
            .Where(revision => current.Contains(revision.Id) && revision.Status == nameof(LearningTrackRevisionStatus.Published))
            .ToDictionaryAsync(revision => revision.Id, token);
    }

    /// <summary>The videos of each revision in their order, each with its picture and what the participant watched of it.</summary>
    private async Task<ILookup<Guid, DeliveredLesson>> LessonsAsync(Guid company, Guid? participantId, Guid[] revisionIds, CancellationToken token)
    {
        var lessons = await db.LearningLessons.AsNoTracking().OfCompany(company).Where(lesson => revisionIds.Contains(lesson.RevisionId))
            .ToListAsync(token);
        var progress = participantId is not { } participant ? [] : await db.LearningProgress.AsNoTracking().OfCompany(company)
            .Where(item => item.ParticipantId == participant && revisionIds.Contains(item.RevisionId))
            .ToDictionaryAsync(item => (item.RevisionId, item.LessonId), token);
        // the picture of each of our videos (chosen for it, or a frame taken when it was converted)
        var videoIds = lessons.Select(lesson => LessonReference.LibraryVideo(lesson.ProviderAssetReference)).OfType<Guid>().Distinct().ToArray();
        var pictures = videoIds.Length == 0 ? [] : (await db.PlatformCourseVideos.AsNoTracking()
                .Where(video => videoIds.Contains(video.Id) && video.ThumbnailUpdatedAt != null)
                .Select(video => new { video.Id, video.ThumbnailUpdatedAt }).ToListAsync(token))
            .ToDictionary(video => video.Id, video => video.ThumbnailUpdatedAt);

        return lessons.OrderBy(lesson => lesson.Position).ToLookup(lesson => lesson.RevisionId, lesson => new DeliveredLesson(
            lesson.Id, lesson.Title, lesson.Description, lesson.Position, lesson.DurationMilliseconds, lesson.SectionTitle, lesson.IsBonus,
            lesson.ProviderAssetReference,
            LessonReference.LibraryVideo(lesson.ProviderAssetReference) is { } videoId ? pictures.GetValueOrDefault(videoId) : null,
            progress.GetValueOrDefault((lesson.RevisionId, lesson.Id)) is { } watched ? ProgressRows.ToDomain(watched) : null));
    }

    private async Task<Dictionary<Guid, DayTraining>> TrainingsAsync(Guid company, IEnumerable<LearningTrackEntity> tracks, CancellationToken token)
    {
        var trainingIds = tracks.Select(track => track.SipatEventId).Distinct().ToArray();
        var trainings =
            from training in db.SipatEvents.AsNoTracking().OfCompany(company)
            join course in db.PlatformCourses.Where(course => course.CoverContentType != null) on training.CourseId equals course.Id into covers
            from cover in covers.DefaultIfEmpty()
            where trainingIds.Contains(training.Id)
            select new { Training = training, Cover = cover == null ? null : new DayCover(cover.Id, cover.CoverUpdatedAt) };
        return (await trainings.ToListAsync(token)).ToDictionary(item => item.Training.Id, item => new DayTraining(
            item.Training.Title, item.Training.StartsAt, item.Training.EndsAt, item.Training.Status.ToString(), item.Cover));
    }
}
