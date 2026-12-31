using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Trainings;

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

    public async Task<Page<TrainingWithVideo>> TrainingsAsync(Guid videoId, ListAsked list, CancellationToken cancellationToken)
    {
        // a company's training goes by the name and the dates the company gave it; a model only has its own name
        var rows = db.PlatformCourseVideoLinks.AsNoTracking().Where(link => link.VideoId == videoId)
            .LeftJoin(db.SipatEvents, link => link.CourseId, sipat => sipat.CourseId, (link, sipat) => new
            {
                link.CourseId,
                Title = sipat!.Title ?? link.Course.Title,
                link.Course.TenantId,
                SipatEventId = (Guid?)sipat.Id,
                StartsAt = (DateTimeOffset?)sipat.StartsAt,
                EndsAt = (DateTimeOffset?)sipat.EndsAt,
            })
            .LeftJoin(db.Tenants, training => training.TenantId, company => company.Id, (training, company) => new { Training = training, Company = company!.Name });
        if (list.Words is { } words)
        {
            var pattern = SearchPattern.Containing(words);
            rows = rows.Where(row => EF.Functions.ILike(row.Training.Title, pattern, SearchPattern.Escape) || EF.Functions.ILike(row.Company!, pattern, SearchPattern.Escape));
        }

        var (column, down) = list.OrderOr(TrainingWithVideo.Newest);
        var ordered = column switch
        {
            TrainingWithVideoColumn.Title => rows.By(row => row.Training.Title, down),
            TrainingWithVideoColumn.Company => rows.ByOptional(row => row.Company, down),
            _ => rows.ByOptional(row => row.Training.StartsAt, down),
        };
        return await ordered.ThenBy(row => row.Training.Title).ThenBy(row => row.Training.CourseId)
            .PageAsync(list.Page, row => new TrainingWithVideo(row.Training.CourseId, row.Training.Title, row.Training.SipatEventId, row.Training.TenantId, row.Company,
                row.Training.StartsAt, row.Training.EndsAt), cancellationToken);
    }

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
