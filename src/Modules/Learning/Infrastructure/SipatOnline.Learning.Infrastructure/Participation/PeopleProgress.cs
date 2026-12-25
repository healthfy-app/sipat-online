using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Contracts;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Infrastructure.Participation;

public sealed class PeopleProgress(PlatformDbContext db) : IPeopleProgress
{
    public async Task<IReadOnlyDictionary<Guid, LessonTally>> LessonsAsync(
        Guid companyId, IReadOnlyCollection<Guid> personIds, CancellationToken cancellationToken)
    {
        var assignments = await db.LearningAssignments.AsNoTracking().OfCompany(companyId)
            .Where(assignment => assignment.RevokedAt == null && personIds.Contains(assignment.ParticipantId))
            .Select(assignment => new { assignment.ParticipantId, assignment.TrackId })
            .ToListAsync(cancellationToken);
        var published = await PublishedAsync(companyId, assignments.Select(assignment => assignment.TrackId).Distinct().ToArray(), cancellationToken);
        var given = assignments.Where(assignment => published.ContainsKey(assignment.TrackId))
            .Select(assignment => (assignment.ParticipantId, Day: published[assignment.TrackId])).ToArray();
        var finished = await FinishedAsync(companyId, personIds, given.Select(item => item.Day.RevisionId).Distinct().ToArray(), cancellationToken);
        return given.GroupBy(item => item.ParticipantId).ToDictionary(person => person.Key, person =>
        {
            var lessons = person.Sum(item => item.Day.Lessons);
            var done = person.SelectMany(item => finished[(person.Key, item.Day.RevisionId)]).Distinct().Count();
            return new LessonTally(lessons, Math.Min(done, lessons));
        });
    }

    public async Task<TrainingTally> OfPersonAsync(Guid companyId, Guid personId, CancellationToken cancellationToken) => new(
        await db.LearningProgress.AsNoTracking().OfCompany(companyId).CountAsync(item => item.ParticipantId == personId, cancellationToken),
        await db.LearningActivityOutcomes.AsNoTracking().OfCompany(companyId).CountAsync(item => item.ParticipantId == personId, cancellationToken),
        await db.GameQuestionAnswers.AsNoTracking().OfCompany(companyId).CountAsync(item => item.ParticipantId == personId, cancellationToken),
        await db.ParticipationCertificates.AsNoTracking().OfCompany(companyId).CountAsync(item => item.ParticipantId == personId, cancellationToken),
        await db.PrizeDrawEntries.AsNoTracking().OfCompany(companyId).CountAsync(item => item.ParticipantId == personId, cancellationToken),
        await db.PlaybackQualitySessions.AsNoTracking().OfCompany(companyId).CountAsync(item => item.ParticipantId == personId, cancellationToken));

    /// <summary>The published revision of each of these days, with how many lessons it has. A day with nothing published, or with bonus lessons only, is left out.</summary>
    private async Task<IReadOnlyDictionary<Guid, (Guid RevisionId, int Lessons)>> PublishedAsync(Guid companyId, Guid[] trackIds, CancellationToken cancellationToken)
    {
        var tracks = await db.LearningTracks.AsNoTracking().OfCompany(companyId)
            .Where(track => trackIds.Contains(track.Id) && track.CurrentRevisionId != null)
            .Select(track => new { track.Id, RevisionId = track.CurrentRevisionId!.Value })
            .ToListAsync(cancellationToken);
        var currentIds = tracks.Select(track => track.RevisionId).Distinct().ToArray();
        var publishedIds = await db.LearningTrackRevisions.AsNoTracking().OfCompany(companyId)
            .Where(revision => currentIds.Contains(revision.Id) && revision.Status == nameof(LearningTrackRevisionStatus.Published))
            .Select(revision => revision.Id)
            .ToArrayAsync(cancellationToken);
        var lessons = await db.LearningLessons.AsNoTracking().OfCompany(companyId)
            .Where(lesson => publishedIds.Contains(lesson.RevisionId) && !lesson.IsBonus)
            .GroupBy(lesson => lesson.RevisionId)
            .Select(group => new { group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Key, group => group.Count, cancellationToken);
        return tracks.Where(track => lessons.ContainsKey(track.RevisionId))
            .ToDictionary(track => track.Id, track => (track.RevisionId, lessons[track.RevisionId]));
    }

    /// <summary>The lessons each person finished in these revisions, bonus ones aside.</summary>
    private async Task<ILookup<(Guid ParticipantId, Guid RevisionId), Guid>> FinishedAsync(
        Guid companyId, IReadOnlyCollection<Guid> personIds, Guid[] revisionIds, CancellationToken cancellationToken)
    {
        var lessons = db.LearningLessons.OfCompany(companyId).Where(lesson => !lesson.IsBonus);
        var rows = await db.LearningProgress.AsNoTracking().OfCompany(companyId)
            .Where(progress => personIds.Contains(progress.ParticipantId) && revisionIds.Contains(progress.RevisionId) && progress.CompletedAt != null &&
                lessons.Any(lesson => lesson.RevisionId == progress.RevisionId && lesson.Id == progress.LessonId))
            .Select(progress => new { progress.ParticipantId, progress.RevisionId, progress.LessonId })
            .ToListAsync(cancellationToken);
        return rows.ToLookup(row => (row.ParticipantId, row.RevisionId), row => row.LessonId);
    }
}
