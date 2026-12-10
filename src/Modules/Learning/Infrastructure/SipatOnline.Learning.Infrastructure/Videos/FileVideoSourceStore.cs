using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Videos;

/// <summary>The original in <c>WorkPath/{videoId:N}/{videoId:N}.video</c>, a folder that is removed when the conversion ends.</summary>
public sealed class FileVideoSourceStore(
    VideoConversionOptions options,
    IPlatformCourseVideoStorage storage) : IVideoSourceStore
{
    private const int CopyBufferSize = 81_920;

    public async Task<Result<StoredPlatformVideo>> SaveAsync(
        Guid videoId, Stream content, string contentType, long declaredSize, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(options.WorkPath))
        {
            return Result<StoredPlatformVideo>.Failure(new DomainError(
                "learning.platform_course.storage_unconfigured",
                "A pasta de conversão de vídeos não está configurada neste ambiente."));
        }

        var saved = false;
        try
        {
            var result = await EfVideoConversionQueue.SourceStorage(options, videoId)
                .SaveAsync(videoId, content, contentType, declaredSize, cancellationToken);
            saved = result.IsSuccess;
            return result;
        }
        finally
        {
            if (!saved)
            {
                EfVideoConversionQueue.DeleteFolder(EfVideoConversionQueue.WorkFolder(options, videoId));
            }
        }
    }

    public Task<string?> GetLocalCopyAsync(Guid videoId, string jobFolder, CancellationToken cancellationToken)
    {
        var source = EfVideoConversionQueue.SourcePath(options, videoId);
        return Task.FromResult(File.Exists(source) ? source : null);
    }

    public async Task<bool> CopyFromRenditionAsync(Guid videoId, VideoRendition rendition, CancellationToken cancellationToken)
    {
        await using var current = await storage.OpenReadAsync(videoId, rendition, cancellationToken);
        if (current is null)
        {
            return false;
        }

        Directory.CreateDirectory(EfVideoConversionQueue.WorkFolder(options, videoId));
        await using var source = new FileStream(
            EfVideoConversionQueue.SourcePath(options, videoId),
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            CopyBufferSize,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        await current.CopyToAsync(source, cancellationToken);
        return true;
    }

    public Task DeleteAsync(Guid videoId, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(options.WorkPath))
        {
            EfVideoConversionQueue.DeleteFolder(EfVideoConversionQueue.WorkFolder(options, videoId));
        }

        return Task.CompletedTask;
    }
}
