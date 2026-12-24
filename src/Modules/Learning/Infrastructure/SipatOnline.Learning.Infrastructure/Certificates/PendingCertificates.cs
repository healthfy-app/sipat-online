using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Domain.Tracks;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Learning.Infrastructure.Certificates;

/// <summary>
/// Who concluded a training and has no certificate of it, in every company. The database does the whole work: it looks
/// only at people who finished at least one video of the training, adds up each training per person and hands back the
/// first <c>limit</c> that concluded, oldest first. Nothing of the others leaves it.
/// </summary>
internal static class PendingCertificates
{
    public static async Task<IReadOnlyList<PendingCertificate>> ListAsync(PlatformDbContext db, TimeProvider clock, int limit, CancellationToken token)
    {
        // grouped, filtered, ordered and cut in the database (GROUP BY, HAVING, ORDER BY, LIMIT)
        var concluded = await Results(db, Held(db))
            .GroupBy(row => new { row.TenantId, row.ParticipantId, row.SipatEventId })
            .Where(group => group.Count(row => !(row.RevisionPublished && row.Total > 0 && row.Watched >= row.Total)) == 0 &&
                group.Sum(row => row.Duration) > 0)
            .Select(group => new
            {
                group.Key.TenantId,
                group.Key.ParticipantId,
                group.Key.SipatEventId,
                CompletedAt = group.Max(row => row.LastWatched)
            })
            .OrderBy(item => item.CompletedAt)
            .Take(limit)
            .ToListAsync(token);

        // every content of a concluded training was watched to the end, so the date is always there
        return concluded
            .Select(item => new PendingCertificate(item.TenantId, item.ParticipantId, item.SipatEventId, item.CompletedAt ?? clock.GetUtcNow()))
            .ToArray();
    }

    /// <summary>The contents people have, in published trainings where they finished at least one video and have no certificate yet.</summary>
    private static IQueryable<HeldContent> Held(PlatformDbContext db)
    {
        var published = nameof(LearningTrackRevisionStatus.Published);
        return
            from assignment in db.LearningAssignments.AsNoTracking()
            where assignment.RevokedAt == null
            join track in db.LearningTracks.AsNoTracking()
                on new { assignment.TenantId, Id = assignment.TrackId } equals new { track.TenantId, track.Id }
            join sipat in db.SipatEvents.AsNoTracking()
                on new { track.TenantId, Id = track.SipatEventId } equals new { sipat.TenantId, sipat.Id }
            where sipat.Status == SipatEventStatus.Published
            // it depends only on the person and the training, so it keeps or leaves out a whole training: someone who
            // never finished a video of it cannot have concluded it, and the counts below are not worked out for them
            where (from progress in db.LearningProgress
                   join done in db.LearningTracks on new { progress.TenantId, Id = progress.TrackId } equals new { done.TenantId, done.Id }
                   where progress.TenantId == assignment.TenantId && progress.ParticipantId == assignment.ParticipantId &&
                       progress.CompletedAt != null && done.SipatEventId == track.SipatEventId
                   select progress.Id).Any()
            where db.Users.Any(user => user.TenantId == assignment.TenantId && user.Id == assignment.ParticipantId)
            where !db.ParticipationCertificates.Any(certificate => certificate.TenantId == assignment.TenantId &&
                certificate.ParticipantId == assignment.ParticipantId && certificate.SipatEventId == track.SipatEventId)
            select new HeldContent
            {
                Assignment = assignment,
                Track = track,
                RevisionPublished = db.LearningTrackRevisions.Any(revision => revision.Id == track.CurrentRevisionId &&
                    revision.TrackId == track.Id && revision.Status == published)
            };
    }

    /// <summary>
    /// How each person is in each content they have, by the same rule as <see cref="CertificateCandidates"/>: every video
    /// of the current version, extras apart, watched to the end.
    /// </summary>
    private static IQueryable<ContentResult> Results(PlatformDbContext db, IQueryable<HeldContent> contents) =>
        from held in contents
        select new ContentResult
        {
            TenantId = held.Assignment.TenantId,
            ParticipantId = held.Assignment.ParticipantId,
            SipatEventId = held.Track.SipatEventId,
            RevisionPublished = held.RevisionPublished,
            Total = db.LearningLessons.Count(lesson => lesson.TenantId == held.Track.TenantId &&
                lesson.RevisionId == held.Track.CurrentRevisionId && !lesson.IsBonus),
            Duration = (from lesson in db.LearningLessons
                        where lesson.TenantId == held.Track.TenantId && lesson.RevisionId == held.Track.CurrentRevisionId && !lesson.IsBonus
                        select (long?)lesson.DurationMilliseconds).Sum() ?? 0,
            Watched = db.LearningProgress.Count(progress => progress.TenantId == held.Track.TenantId &&
                progress.ParticipantId == held.Assignment.ParticipantId && progress.RevisionId == held.Track.CurrentRevisionId &&
                progress.CompletedAt != null && db.LearningLessons.Any(lesson =>
                    lesson.Id == progress.LessonId && lesson.RevisionId == progress.RevisionId && !lesson.IsBonus)),
            LastWatched = (from progress in db.LearningProgress
                           where progress.TenantId == held.Track.TenantId && progress.ParticipantId == held.Assignment.ParticipantId &&
                               progress.RevisionId == held.Track.CurrentRevisionId && progress.CompletedAt != null
                           select progress.CompletedAt).Max()
        };

    /// <summary>A content a person has.</summary>
    private sealed class HeldContent
    {
        public required LearningAssignmentEntity Assignment { get; init; }

        public required LearningTrackEntity Track { get; init; }

        public bool RevisionPublished { get; init; }
    }

    /// <summary>
    /// The videos of a content that count and how long they are together; how many of them the person watched to the end,
    /// and when they finished the last one.
    /// </summary>
    private sealed class ContentResult
    {
        public Guid TenantId { get; init; }

        public Guid ParticipantId { get; init; }

        public Guid SipatEventId { get; init; }

        public bool RevisionPublished { get; init; }

        public int Total { get; init; }

        public long Duration { get; init; }

        public int Watched { get; init; }

        public DateTimeOffset? LastWatched { get; init; }
    }
}
