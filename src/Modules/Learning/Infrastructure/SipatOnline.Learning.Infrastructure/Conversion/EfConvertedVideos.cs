using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Conversion;

/// <summary>The library row of a video, written by one statement each, inside the conversion's transaction.</summary>
public sealed class EfConvertedVideos(PlatformDbContext db) : IConvertedVideos
{
    private const string Ready = nameof(PlatformVideoStatus.Ready);
    private const string Processing = nameof(PlatformVideoStatus.Processing);
    private const string FailedVideo = nameof(PlatformVideoStatus.Failed);

    public async Task<bool?> IsReadyAsync(Guid videoId, CancellationToken cancellationToken)
    {
        var status = await db.PlatformCourseVideos.AsNoTracking()
            .Where(video => video.Id == videoId)
            .Select(video => video.Status)
            .SingleOrDefaultAsync(cancellationToken);
        return status is null ? null : status == Ready;
    }

    public async Task<bool> AddSd480Async(Guid videoId, CancellationToken cancellationToken) =>
        await db.PlatformCourseVideos
            .Where(video => video.Id == videoId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(video => video.HasSd480, true), cancellationToken) > 0;

    public async Task<bool> MarkConvertedAsync(Guid videoId, ConvertedVideo converted, CancellationToken cancellationToken) =>
        await db.PlatformCourseVideos
            .Where(video => video.Id == videoId)
            .ExecuteUpdateAsync(setters =>
            {
                setters
                    .SetProperty(video => video.HasFhd1080, converted.HasFhd1080)
                    .SetProperty(video => video.HasSd480, true)
                    .SetProperty(video => video.Status, Ready)
                    .SetProperty(video => video.ProcessingError, (string?)null)
                    // Every version is mp4 now (R2 stores them as video/mp4), whatever was uploaded.
                    .SetProperty(video => video.ContentType, "video/mp4")
                    .SetProperty(video => video.SizeBytes, converted.SizeBytes);
                if (converted.DurationMilliseconds is { } milliseconds)
                {
                    setters.SetProperty(video => video.DurationMilliseconds, milliseconds);
                }
            }, cancellationToken) > 0;

    public async Task SetPosterIfNoneAsync(Guid videoId, byte[] poster, DateTimeOffset at, CancellationToken cancellationToken)
    {
        if (await db.PlatformCourseVideos
                .Where(video => video.Id == videoId && video.ThumbnailContentType == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(video => video.ThumbnailContentType, "image/jpeg")
                    .SetProperty(video => video.ThumbnailUpdatedAt, at), cancellationToken) > 0)
        {
            await db.PlatformVideoThumbnails.Where(item => item.VideoId == videoId).ExecuteDeleteAsync(cancellationToken);
            db.PlatformVideoThumbnails.Add(new PlatformVideoThumbnailEntity { VideoId = videoId, Data = poster });
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    public Task FailUploadAsync(Guid videoId, string error, CancellationToken cancellationToken) =>
        db.PlatformCourseVideos
            .Where(video => video.Id == videoId && video.Status == Processing)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(video => video.Status, FailedVideo)
                .SetProperty(video => video.ProcessingError, error), cancellationToken);
}
