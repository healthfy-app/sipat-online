using SipatOnline.Learning.Application.Catalog.Covers;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Domain.Assignments;
using SipatOnline.Learning.Domain.Distribution;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Infrastructure.Distribution;

public sealed class EfDistributedTracks(PlatformDbContext db, ICourseCoverStore covers) : IDistributedTracks
{
    public async Task AddAsync(
        LearningTrack track, LearningTrackRevision revision, DayContent content, IReadOnlyList<LearningAssignment> given, CancellationToken token)
    {
        var day = TrackRows.ToEntity(track);
        day.SourceCourseId = content.Course.Id;
        db.LearningTracks.Add(day);
        db.LearningTrackRevisions.Add(TrackRows.ToEntity(revision));
        db.LearningLessons.AddRange(content.Lessons.Select(lesson => TrackRows.ToEntity(lesson, day.TenantId, day.Id, revision.Id)));
        var cover = await covers.FindAsync(content.Course.Id, token);
        db.LearningContentSnapshots.Add(new LearningContentSnapshotEntity
        {
            RevisionId = revision.Id,
            TenantId = revision.TenantId.Value,
            SourceCourseId = content.Course.Id,
            ContentJson = FrozenContent.Write(content.Content),
            CoverData = cover?.Data,
            CoverContentType = cover?.ContentType
        });
        db.LearningAssignments.AddRange(given.Select(TrackRows.ToEntity));
    }
}
