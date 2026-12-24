using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Domain.Assignments;
using SipatOnline.Learning.Domain.Distribution;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Infrastructure.Distribution;

public sealed class EfDistributedTracks(PlatformDbContext db) : IDistributedTracks
{
    public Task AddAsync(
        LearningTrack track, LearningTrackRevision revision, DayContent content, IReadOnlyList<LearningAssignment> given, CancellationToken token)
    {
        var day = TrackRows.ToEntity(track);
        day.SourceCourseId = content.Course.Id;
        db.LearningTracks.Add(day);
        db.LearningTrackRevisions.Add(TrackRows.ToEntity(revision));
        db.LearningLessons.AddRange(content.Lessons.Select(lesson => TrackRows.ToEntity(lesson, day.TenantId, day.Id, revision.Id)));
        db.LearningContentSnapshots.Add(new LearningContentSnapshotEntity
        {
            RevisionId = revision.Id,
            TenantId = revision.TenantId.Value,
            SourceCourseId = content.Course.Id,
            ContentJson = FrozenContent.Write(content.Content),
        });
        db.LearningAssignments.AddRange(given.Select(TrackRows.ToEntity));
        return Task.CompletedTask;
    }
}
