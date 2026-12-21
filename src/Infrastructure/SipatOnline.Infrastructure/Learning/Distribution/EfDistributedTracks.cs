using System.Text.Json;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Infrastructure.Learning;

/// <summary>Adds the lessons and the frozen content of a day just created, beside the track the learning store added.</summary>
public sealed class EfDistributedTracks(PlatformDbContext db, IPlatformCourseCatalogStore catalog) : IDistributedTracks
{
    public async Task AddContentAsync(Guid tenantId, LearningTrack track, LearningTrackRevision revision, Guid sourceCourseId,
        IReadOnlyList<string?> sectionTitles, LearningContentSnapshot content, CancellationToken token)
    {
        // the track does not know the course it came from: it is marked on the row the learning store just added
        db.LearningTracks.Local.Single(item => item.Id == track.Id).SourceCourseId = sourceCourseId;
        db.LearningLessons.AddRange(revision.Lessons.Select(item => new LearningLessonEntity
        {
            Id = item.Id,
            TenantId = tenantId,
            TrackId = track.Id,
            RevisionId = revision.Id,
            Title = item.Title,
            Description = item.Description,
            Position = item.Position,
            ProviderAssetReference = item.ProviderAssetReference,
            DurationMilliseconds = item.DurationMilliseconds,
            IsBonus = item.IsBonus,
            SectionTitle = sectionTitles[item.Position - 1]
        }));
        var cover = await catalog.GetCoverAsync(sourceCourseId, token);
        db.LearningContentSnapshots.Add(new LearningContentSnapshotEntity
        {
            RevisionId = revision.Id,
            TenantId = tenantId,
            SourceCourseId = sourceCourseId,
            ContentJson = JsonSerializer.Serialize(content, EfLearningEngagementStore.JsonOptions),
            CoverData = cover?.Data,
            CoverContentType = cover?.ContentType
        });
    }
}
