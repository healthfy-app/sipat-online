using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Identity.Infrastructure.Platform;

/// <summary>
/// How many lessons each person has in the published trainings given to them, and which of those they finished. Bonus
/// lessons and trainings with nothing published do not count.
/// </summary>
public sealed class EmployeeLessonProgress(PlatformDbContext dbContext)
{
    public async Task<(Dictionary<Guid, int> Totals, Dictionary<Guid, HashSet<Guid>> Completed)> OfAsync(
        Guid tenantId, IReadOnlyCollection<Guid> participantIds, CancellationToken cancellationToken)
    {
        var assignments = await dbContext.LearningAssignments.AsNoTracking()
            .Where(assignment =>
                assignment.TenantId == tenantId &&
                assignment.RevokedAt == null &&
                participantIds.Contains(assignment.ParticipantId))
            .Select(assignment => new AssignmentRow(assignment.ParticipantId, assignment.TrackId))
            .ToListAsync(cancellationToken);
        var trackIds = assignments.Select(assignment => assignment.TrackId).Distinct().ToArray();
        var tracks = await dbContext.LearningTracks.AsNoTracking()
            .Where(track =>
                track.TenantId == tenantId &&
                trackIds.Contains(track.Id) &&
                track.CurrentRevisionId != null)
            .Select(track => new TrackRevisionRow(track.Id, track.CurrentRevisionId!.Value))
            .ToListAsync(cancellationToken);
        var revisionIds = tracks.Select(track => track.RevisionId).Distinct().ToArray();
        var publishedRevisionIds = await dbContext.LearningTrackRevisions.AsNoTracking()
            .Where(revision =>
                revision.TenantId == tenantId &&
                revisionIds.Contains(revision.Id) &&
                revision.Status == nameof(LearningTrackRevisionStatus.Published))
            .Select(revision => revision.Id)
            .ToArrayAsync(cancellationToken);
        var lessonCounts = await dbContext.LearningLessons.AsNoTracking()
            .Where(lesson => lesson.TenantId == tenantId && publishedRevisionIds.Contains(lesson.RevisionId) && !lesson.IsBonus)
            .GroupBy(lesson => lesson.RevisionId)
            .Select(group => new RevisionLessonCount(group.Key, group.Count()))
            .ToListAsync(cancellationToken);

        var lessonsByRevision = lessonCounts.ToDictionary(item => item.RevisionId, item => item.Count);
        var publishedTrackRevisions = tracks
            .Where(track => publishedRevisionIds.Contains(track.RevisionId) &&
                            lessonsByRevision.ContainsKey(track.RevisionId))
            .ToDictionary(track => track.TrackId, track => track.RevisionId);
        var assignedRevisions = assignments
            .Where(assignment => publishedTrackRevisions.ContainsKey(assignment.TrackId))
            .Select(assignment => new AssignmentRevision(
                assignment.ParticipantId,
                publishedTrackRevisions[assignment.TrackId]))
            .ToArray();
        var assignedRevisionPairs = assignedRevisions
            .Select(assignment => (assignment.ParticipantId, assignment.RevisionId))
            .ToHashSet();
        var assignedRevisionIds = assignedRevisions.Select(assignment => assignment.RevisionId).Distinct().ToArray();
        var completedProgress = await dbContext.LearningProgress.AsNoTracking()
            .Where(progress =>
                progress.TenantId == tenantId &&
                participantIds.Contains(progress.ParticipantId) &&
                assignedRevisionIds.Contains(progress.RevisionId) &&
                progress.CompletedAt != null &&
                dbContext.LearningLessons.Any(lesson =>
                    lesson.TenantId == tenantId &&
                    lesson.RevisionId == progress.RevisionId &&
                    lesson.Id == progress.LessonId &&
                    !lesson.IsBonus))
            .Select(progress => new CompletedLessonRow(
                progress.ParticipantId,
                progress.RevisionId,
                progress.LessonId))
            .ToListAsync(cancellationToken);

        var totalsByParticipant = new Dictionary<Guid, int>();
        var completedByParticipant = new Dictionary<Guid, HashSet<Guid>>();
        foreach (var assignment in assignedRevisions)
        {
            totalsByParticipant[assignment.ParticipantId] =
                totalsByParticipant.GetValueOrDefault(assignment.ParticipantId) +
                lessonsByRevision[assignment.RevisionId];
        }

        foreach (var progress in completedProgress)
        {
            if (!assignedRevisionPairs.Contains((progress.ParticipantId, progress.RevisionId)))
            {
                continue;
            }

            if (!completedByParticipant.TryGetValue(progress.ParticipantId, out var completedLessonIds))
            {
                completedLessonIds = [];
                completedByParticipant.Add(progress.ParticipantId, completedLessonIds);
            }

            completedLessonIds.Add(progress.LessonId);
        }

        return (totalsByParticipant, completedByParticipant);
    }
}
