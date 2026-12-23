using System.Text.Json;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Domain.Tracks;
using SipatOnline.Learning.Infrastructure.Tracks;

namespace SipatOnline.Learning.Infrastructure.Distribution;

public sealed class EfDistributedTracks(PlatformDbContext db, ICourseCoverStore covers) : IDistributedTracks
{
    public async Task AddAsync(LearningTrack track, LearningTrackRevision revision, Guid sourceCourseId,
        IReadOnlyList<string?> sectionTitles, LearningContentSnapshot content, CancellationToken token)
    {
        var day = TrackRows.ToEntity(track);
        day.SourceCourseId = sourceCourseId;
        db.LearningTracks.Add(day);
        db.LearningTrackRevisions.Add(TrackRows.ToEntity(revision));
        db.LearningLessons.AddRange(revision.Lessons.Select(lesson => TrackRows.ToEntity(lesson, revision, sectionTitles[lesson.Position - 1])));
        var cover = await covers.FindAsync(sourceCourseId, token);
        db.LearningContentSnapshots.Add(new LearningContentSnapshotEntity
        {
            RevisionId = revision.Id,
            TenantId = revision.TenantId.Value,
            SourceCourseId = sourceCourseId,
            ContentJson = JsonSerializer.Serialize(content, SnapshotJson.Options),
            CoverData = cover?.Data,
            CoverContentType = cover?.ContentType
        });
    }
}
