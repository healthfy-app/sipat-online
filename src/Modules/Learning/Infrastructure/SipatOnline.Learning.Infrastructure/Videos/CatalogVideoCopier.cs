using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Infrastructure.Videos;

/// <summary>Copies every library video from file storage to another storage, reporting its bitrate.</summary>
public sealed class CatalogVideoCopier(
    PlatformDbContext db,
    FilePlatformCourseVideoStorage source,
    IPlatformCourseVideoStorage target)
{
    public const double HeavyMbps = 3.0;

    public async Task<IReadOnlyList<CatalogVideoCopyLine>> CopyAllAsync(CancellationToken cancellationToken)
    {
        var sipat = nameof(VideoProvider.Sipat);
        var videos = await db.PlatformCourseVideos
            .AsNoTracking()
            .Where(video => video.Provider == sipat)
            .OrderBy(video => video.CreatedAt)
            .ThenBy(video => video.Id)
            .ToListAsync(cancellationToken);

        var lines = new List<CatalogVideoCopyLine>(videos.Count);
        foreach (var video in videos) lines.Add(await CopyAsync(video, cancellationToken));
        return lines;
    }

    /// <summary>Copies one video and says how it went. One that fails is a line of the report, and the next ones go on.</summary>
    private async Task<CatalogVideoCopyLine> CopyAsync(PlatformCourseVideoEntity video, CancellationToken cancellationToken)
    {
        var actualSize = video.SizeBytes;
        try
        {
            await using var stream = await source.OpenReadAsync(video.Id, VideoRendition.Hd720, cancellationToken);
            if (stream is null) return Line(video, actualSize, CatalogVideoCopyStatus.SourceMissing);

            // The file on the volume is the truth: it may have been converted in place
            // after the upload, so its length can differ from the stored SizeBytes.
            if (stream.CanSeek) actualSize = stream.Length;
            var saved = await target.SaveAsync(video.Id, stream, video.ContentType, actualSize, cancellationToken);
            if (!saved.IsSuccess) return Line(video, actualSize, CatalogVideoCopyStatus.SaveFailed, saved.Error.Message);

            await CopyRenditionsAsync(video.Id, cancellationToken);
            await KeepSizeAsync(video, actualSize, cancellationToken);
            return Line(video, actualSize, CatalogVideoCopyStatus.Copied);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return Line(video, actualSize, CatalogVideoCopyStatus.SaveFailed, exception.Message);
        }
    }

    private async Task CopyRenditionsAsync(Guid videoId, CancellationToken cancellationToken)
    {
        foreach (var extra in new[] { VideoRendition.Sd480, VideoRendition.Fhd1080 })
        {
            if (source.FindFile(videoId, extra) is { } file) await target.SaveRenditionAsync(videoId, extra, file, cancellationToken);
        }
    }

    private async Task KeepSizeAsync(PlatformCourseVideoEntity video, long actualSize, CancellationToken cancellationToken)
    {
        if (actualSize == video.SizeBytes) return;
        await db.PlatformCourseVideos
            .Where(item => item.Id == video.Id)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(item => item.SizeBytes, actualSize),
                cancellationToken);
    }

    private static CatalogVideoCopyLine Line(PlatformCourseVideoEntity video, long size, CatalogVideoCopyStatus status, string? error = null)
    {
        var mbps = video.DurationMilliseconds > 0
            ? size * 8 / (video.DurationMilliseconds / 1000.0) / 1_000_000
            : 0;
        return new CatalogVideoCopyLine(video.Id, video.Title, status, mbps, mbps > HeavyMbps, error);
    }
}
