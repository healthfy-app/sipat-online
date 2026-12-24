using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Domain.Tracks;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Learning.Infrastructure.Participation;

/// <summary>The days given to a participant, read in a fixed number of queries however many a training has.</summary>
public sealed class EfDeliveredDays(PlatformDbContext db) : IDeliveredDays
{
    public Task<IReadOnlyList<DeliveredDay>> ListAsync(
        TenantId tenantId, Guid participantId, TrainingFreeze freeze, CancellationToken cancellationToken) =>
        ReadAsync(tenantId.Value, participantId, Given(tenantId.Value, participantId).StillRunning(db, freeze), cancellationToken);

    public async Task<DeliveredDay?> FindAsync(TenantId tenantId, Guid participantId, Guid trackId, CancellationToken cancellationToken)
    {
        var given = Given(tenantId.Value, participantId).Where(assignment => assignment.TrackId == trackId);
        return (await ReadAsync(tenantId.Value, participantId, given, cancellationToken)).FirstOrDefault();
    }

    public Task<DeliveredDayTraining?> FindTrainingAsync(TenantId tenantId, Guid participantId, Guid trackId, CancellationToken cancellationToken)
    {
        // on the terms of the whole reading below: only a published revision, and of the day itself, is shown
        var company = tenantId.Value;
        return (
                from assignment in Given(company, participantId)
                join track in db.LearningTracks.AsNoTracking().OfCompany(company) on assignment.TrackId equals track.Id
                join revision in db.LearningTrackRevisions.AsNoTracking().OfCompany(company) on track.CurrentRevisionId equals (Guid?)revision.Id
                join training in db.SipatEvents.AsNoTracking().OfCompany(company) on track.SipatEventId equals training.Id into trainings
                from training in trainings.DefaultIfEmpty()
                where track.Id == trackId && revision.TrackId == trackId && revision.Status == nameof(LearningTrackRevisionStatus.Published)
                select new DeliveredDayTraining(track.SipatEventId, training == null ? null : (DateTimeOffset?)training.EndsAt))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<LearningLessonContext?> FindLessonAsync(
        TenantId tenantId, Guid participantId, Guid trackId, Guid lessonId, CancellationToken cancellationToken)
    {
        // assignment, day and lesson in one query: this runs on every save while a video plays
        var company = tenantId.Value;
        return (
                from assignment in Given(company, participantId)
                join track in db.LearningTracks.AsNoTracking() on assignment.TrackId equals track.Id
                join lesson in db.LearningLessons.AsNoTracking() on track.CurrentRevisionId equals (Guid?)lesson.RevisionId
                where assignment.TrackId == trackId &&
                      track.TenantId == company &&
                      lesson.TenantId == company &&
                      lesson.TrackId == trackId &&
                      lesson.Id == lessonId
                // and when its training ends, for the participant's side to leave out one that ended
                select new LearningLessonContext(trackId, lesson.RevisionId, lesson.Id, lesson.ProviderAssetReference, lesson.DurationMilliseconds,
                    lesson.IsBonus, track.OpensOn, db.SipatEvents.Where(training => training.Id == track.SipatEventId)
                        .Select(training => (DateTimeOffset?)training.EndsAt).FirstOrDefault()))
            .FirstOrDefaultAsync(cancellationToken);
    }

    private IQueryable<LearningAssignmentEntity> Given(Guid company, Guid participantId) =>
        db.LearningAssignments.AsNoTracking().OfCompany(company)
            .Where(assignment => assignment.ParticipantId == participantId && assignment.RevokedAt == null);

    private async Task<IReadOnlyList<DeliveredDay>> ReadAsync(
        Guid company, Guid participantId, IQueryable<LearningAssignmentEntity> given, CancellationToken token)
    {
        var trackIds = await given.OrderByDescending(assignment => assignment.AssignedAt)
            .Select(assignment => assignment.TrackId).ToListAsync(token);
        if (trackIds.Count == 0) return [];

        var distinct = trackIds.Distinct().ToArray();
        var tracks = await db.LearningTracks.AsNoTracking().OfCompany(company).Where(track => distinct.Contains(track.Id))
            .ToDictionaryAsync(track => track.Id, token);
        var revisions = await PublishedAsync(company, tracks.Values, token);
        if (revisions.Count == 0) return [];

        var revisionIds = revisions.Keys.ToArray();
        var lessons = await LessonsAsync(company, participantId, revisionIds, token);
        var covered = (await db.LearningContentSnapshots.AsNoTracking().OfCompany(company)
                .Where(item => revisionIds.Contains(item.RevisionId) && item.CoverData != null)
                .Select(item => item.RevisionId).Distinct().ToListAsync(token))
            .ToHashSet();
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

            days.Add(new DeliveredDay(track.Id, track.SipatEventId, track.Title, track.Description, revisionId, revision.RevisionNumber,
                covered.Contains(revisionId),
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
    private async Task<ILookup<Guid, DeliveredLesson>> LessonsAsync(Guid company, Guid participantId, Guid[] revisionIds, CancellationToken token)
    {
        var lessons = await db.LearningLessons.AsNoTracking().OfCompany(company).Where(lesson => revisionIds.Contains(lesson.RevisionId))
            .ToListAsync(token);
        var progress = await db.LearningProgress.AsNoTracking().OfCompany(company)
            .Where(item => item.ParticipantId == participantId && revisionIds.Contains(item.RevisionId))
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
        return (await db.SipatEvents.AsNoTracking().OfCompany(company).Where(training => trainingIds.Contains(training.Id))
                .Select(training => new
                {
                    training.Id,
                    training.Title,
                    training.StartsAt,
                    training.EndsAt,
                    training.Status,
                    HasCover = db.PlatformCourses.Any(course => course.Id == training.CourseId && course.CoverContentType != null),
                    CoverUpdatedAt = db.PlatformCourses.Where(course => course.Id == training.CourseId && course.CoverContentType != null)
                        .Select(course => course.CoverUpdatedAt).FirstOrDefault(),
                })
                .ToListAsync(token))
            .ToDictionary(training => training.Id, training => new DayTraining(
                training.Title, training.StartsAt, training.EndsAt, training.Status.ToString(), training.HasCover, training.CoverUpdatedAt));
    }
}
