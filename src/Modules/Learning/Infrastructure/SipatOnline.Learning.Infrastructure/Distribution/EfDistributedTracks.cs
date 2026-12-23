using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Domain.Tracks;
using SipatOnline.Learning.Infrastructure.Tracks;

namespace SipatOnline.Learning.Infrastructure.Distribution;

public sealed class EfDistributedTracks(PlatformDbContext db, ICourseCoverStore covers) : IDistributedTracks
{
    public async Task AddAsync(LearningTrack track, LearningTrackRevision revision, DayContent content, CancellationToken token)
    {
        var day = TrackRows.ToEntity(track);
        day.SourceCourseId = content.Course.Id;
        db.LearningTracks.Add(day);
        db.LearningTrackRevisions.Add(TrackRows.ToEntity(revision));
        db.LearningLessons.AddRange(content.Lessons.Select(draft => TrackRows.ToEntity(draft.Lesson, revision, draft.Section)));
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
    }
}
