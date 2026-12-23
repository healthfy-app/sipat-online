using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Infrastructure.Learning;

/// <summary>The catalog as a company sees it, filtered by the database (the company filter keeps others' rows out).</summary>
public sealed class EfCompanyCatalogReads(PlatformDbContext db) : ICompanyCatalogReads
{
    private const int Published = (int)PlatformCourseStatus.Published;
    private const string Uploading = nameof(PlatformVideoStatus.Uploading);

    public async Task<IReadOnlyList<PlatformCourse>> PublishedSubjectsAsync(IReadOnlySet<Guid> except, CancellationToken cancellationToken)
    {
        var left = except.ToArray();
        var courses = await db.PlatformCourses.AsNoTracking()
            // the operation's: a company's own courses are the days of its trainings, never something to start another from
            .Where(course => course.TenantId == null && course.Status == Published && !left.Contains(course.Id))
            .Include(course => course.ModuleLinks)
            .Include(course => course.Lessons)
            .Include(course => course.VideoLinks)
            .ThenInclude(link => link.Video)
            .ThenInclude(video => video.Checkpoints)
            // one query per collection: joined, modules x lessons x videos x checkpoints multiply the rows
            .AsSplitQuery()
            .OrderBy(course => course.Title)
            .ThenBy(course => course.Id)
            .ToListAsync(cancellationToken);
        return courses.Select(EfPlatformCourseCatalogStore.ToDomain).ToArray();
    }

    public async Task<IReadOnlyList<PlatformLibraryVideo>> LibraryAsync(IReadOnlySet<Guid> except, CancellationToken cancellationToken)
    {
        var left = except.ToArray();
        // outside a training a video has no games in the middle: its checkpoints are not read
        var videos = await db.PlatformCourseVideos.AsNoTracking()
            .Where(video => video.Status != Uploading && !left.Contains(video.Id))
            .OrderByDescending(video => video.CreatedAt)
            .ThenBy(video => video.Id)
            .ToListAsync(cancellationToken);
        var courseCounts = await db.PlatformCourseVideoLinks.AsNoTracking()
            .Where(link => !left.Contains(link.VideoId))
            .GroupBy(link => link.VideoId)
            .Select(group => new { VideoId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.VideoId, item => item.Count, cancellationToken);
        return videos.Select(video => new PlatformLibraryVideo(EfPlatformCourseCatalogStore.ToDomain(video), courseCounts.GetValueOrDefault(video.Id))).ToArray();
    }

    public async Task<IReadOnlyList<PlatformCourseVideo>> OwnVideosAsync(Guid tenantId, CancellationToken cancellationToken) =>
        (await db.PlatformCourseVideos.AsNoTracking()
            .Where(video => video.OwnerTenantId == tenantId && video.Status != Uploading)
            .OrderByDescending(video => video.CreatedAt)
            .ThenBy(video => video.Id)
            .ToListAsync(cancellationToken))
        .Select(video => EfPlatformCourseCatalogStore.ToDomain(video)).ToArray();
}
