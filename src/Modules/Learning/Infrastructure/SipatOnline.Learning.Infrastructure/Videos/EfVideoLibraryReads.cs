using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Infrastructure.Catalog;

namespace SipatOnline.Learning.Infrastructure.Videos;

/// <summary>
/// The library read from PostgreSQL; the company filter keeps other companies' videos out. Outside a training a video has
/// no games in the middle, so they are not read.
/// </summary>
public sealed class EfVideoLibraryReads(PlatformDbContext db) : IVideoLibraryReads
{
    public async Task<PlatformCourseVideo?> FindAsync(Guid videoId, CancellationToken cancellationToken) =>
        (await db.PlatformCourseVideos.AsNoTracking().SingleOrDefaultAsync(video => video.Id == videoId, cancellationToken))?.ToDomain();

    public async Task<IReadOnlyList<PlatformCourseVideo>> FindManyAsync(IReadOnlyCollection<Guid> videoIds, CancellationToken cancellationToken) =>
        videoIds.Count == 0
            ? []
            : (await db.PlatformCourseVideos.AsNoTracking().Where(video => videoIds.Contains(video.Id)).ToListAsync(cancellationToken))
                .Select(video => video.ToDomain()).ToArray();

    public async Task<PlatformCourseVideo?> FindExternalAsync(VideoProvider provider, string externalId, CancellationToken cancellationToken)
    {
        var name = provider.ToString();
        return (await db.PlatformCourseVideos.AsNoTracking()
            .SingleOrDefaultAsync(video => video.Provider == name && video.ExternalId == externalId, cancellationToken))?.ToDomain();
    }

    public async Task<IReadOnlyList<PlatformLibraryVideo>> ListAsync(CancellationToken cancellationToken)
    {
        var videos = await db.PlatformCourseVideos.AsNoTracking()
            .Where(video => video.Status != VideoRows.Uploading)
            .OrderByDescending(video => video.CreatedAt)
            .ThenBy(video => video.Id)
            .ToListAsync(cancellationToken);
        var courseCounts = await db.PlatformCourseVideoLinks.AsNoTracking()
            .GroupBy(link => link.VideoId)
            .Select(group => new { VideoId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.VideoId, item => item.Count, cancellationToken);
        return videos.Select(video => new PlatformLibraryVideo(video.ToDomain(), courseCounts.GetValueOrDefault(video.Id))).ToArray();
    }

    public Task<Page<UsingTraining>> TrainingsAsync(Guid videoId, ListAsked list, CancellationToken cancellationToken) =>
        db.TrainingsUsingAsync(db.PlatformCourseVideoLinks.Where(link => link.VideoId == videoId).Select(link => link.CourseId), list, cancellationToken);

    public async Task<IReadOnlyList<PlatformCourseVideo>> ListUploadingAsync(DateTimeOffset since, CancellationToken cancellationToken) =>
        (await db.PlatformCourseVideos.AsNoTracking()
            .Where(video => video.Status == VideoRows.Uploading && video.CreatedAt >= since)
            .OrderByDescending(video => video.CreatedAt)
            .ThenBy(video => video.Id)
            .ToListAsync(cancellationToken))
        .Select(video => video.ToDomain()).ToArray();

    public async Task<VideoUsage> UsageAsync(Guid videoId, CancellationToken cancellationToken)
    {
        var trainings = await db.PlatformCourseVideoLinks.CountAsync(link => link.VideoId == videoId, cancellationToken);
        var identity = await db.PlatformCourseVideos.AsNoTracking()
            .Where(video => video.Id == videoId)
            .Select(video => new { video.Provider, video.ExternalId })
            .SingleOrDefaultAsync(cancellationToken);
        var provider = identity is not null && Enum.TryParse<VideoProvider>(identity.Provider, out var parsed) ? parsed : VideoProvider.Sipat;
        var reference = LessonReference.For(videoId, provider, identity?.ExternalId);
        var delivered = await db.LearningLessons.CountAsync(lesson => lesson.ProviderAssetReference == reference, cancellationToken);
        return new VideoUsage(trainings, delivered);
    }
}
