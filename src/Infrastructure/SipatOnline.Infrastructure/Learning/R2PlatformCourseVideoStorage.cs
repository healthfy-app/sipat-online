using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.Logging;
using Amazon.S3;
using Amazon.S3.Model;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Infrastructure.Learning;

public sealed class R2PlatformCourseVideoStorage(
    IAmazonS3 s3,
    R2StorageOptions options,
    TimeProvider clock,
    ILogger<R2PlatformCourseVideoStorage>? logger = null) : IPlatformCourseVideoStorage
{
    private bool UsesHttp => options.UsesHttp;

    /// <summary>The domain of the videos when there is one; otherwise the storage's own address, where the signed links point.</summary>
    public Uri? PlaybackOrigin { get; } = new(
        new Uri(string.IsNullOrEmpty(options.PublicBaseUrl) ? options.ServiceUrl : options.PublicBaseUrl)
            .GetLeftPart(UriPartial.Authority));

    public static string KeyFor(Guid videoId, VideoRendition rendition) => rendition switch
    {
        VideoRendition.Sd480 => $"videos/{videoId:N}/480p.mp4",
        VideoRendition.Fhd1080 => $"videos/{videoId:N}/1080p.mp4",
        VideoRendition.DubEs => $"videos/{videoId:N}/audio/es.m4a",
        _ => $"videos/{videoId:N}/720p.mp4"
    };

    public async Task<Result<StoredPlatformVideo>> SaveAsync(
        Guid videoId,
        Stream content,
        string contentType,
        long declaredSize,
        CancellationToken cancellationToken)
    {
        var staged = await VideoUploadValidation.StageAsync(videoId, content, contentType, declaredSize, cancellationToken);
        if (!staged.IsSuccess)
        {
            return Result<StoredPlatformVideo>.Failure(staged.Error);
        }

        using var upload = staged.Value;
        await s3.PutObjectAsync(new PutObjectRequest
        {
            BucketName = options.Bucket,
            Key = KeyFor(videoId, VideoRendition.Hd720),
            FilePath = upload.Path,
            ContentType = contentType,
            // The SDK only allows unsigned payloads over HTTPS (always true for R2; HTTP is the local test MinIO).
            DisablePayloadSigning = !UsesHttp
        }, cancellationToken);

        return Result<StoredPlatformVideo>.Success(new StoredPlatformVideo(contentType, upload.SizeBytes));
    }

    public async Task<Stream?> OpenReadAsync(Guid videoId, VideoRendition rendition, CancellationToken cancellationToken)
    {
        try
        {
            var response = await s3.GetObjectAsync(options.Bucket, KeyFor(videoId, rendition), cancellationToken);
            return response.ResponseStream;
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<VideoByteRange?> OpenRangeAsync(
        Guid videoId, VideoRendition rendition, long? from, long? to, CancellationToken cancellationToken)
    {
        // the copy this machine keeps comes first: it is faster than a trip to the storage, and it is there when the storage is not
        if (OpenLocalCopy(videoId, rendition) is { } copy)
        {
            return await StretchStream.OfAsync(copy, from, to, localCopy: true);
        }

        var request = new GetObjectRequest { BucketName = options.Bucket, Key = KeyFor(videoId, rendition) };
        if (from is { } start)
        {
            // the storage trims an end beyond the file by itself
            request.ByteRange = to is { } end ? new ByteRange(start, end) : new ByteRange($"bytes={start}-");
        }

        try
        {
            var response = await s3.GetObjectAsync(request, cancellationToken);
            // "bytes 100-199/1000": the stretch the storage really sends, and the size of the whole file
            if (from is not null
                && ContentRangeHeaderValue.TryParse(response.ContentRange, out var sent)
                && sent is { From: { } first, To: { } last, Length: { } whole })
            {
                return new VideoByteRange(response.ResponseStream, first, last, whole, response);
            }

            var length = response.ContentLength;
            return new VideoByteRange(response.ResponseStream, 0, length - 1, length, response);
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable)
        {
            throw new VideoRangeNotSatisfiableException(null);
        }
    }

    /// <summary>
    /// The file in the copy of the bucket (see <see cref="R2StorageOptions.LocalCopyPath"/>), or null when there is no
    /// copy or the file is not in it yet. The copy is written whole under another name and only then given its own, so
    /// a file found here is never half a file.
    /// </summary>
    private FileStream? OpenLocalCopy(Guid videoId, VideoRendition rendition)
    {
        if (string.IsNullOrEmpty(options.LocalCopyPath))
        {
            return null;
        }

        var path = LocalCopyFile(videoId, rendition);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            // the copy may be replacing or removing this very file: neither is held back by a reader
            return new FileStream(
                path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete,
                128 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // removed between the look and the opening, or not readable: the storage answers
            return null;
        }
    }

    private string LocalCopyFile(Guid videoId, VideoRendition rendition) =>
        Path.Combine(options.LocalCopyPath, KeyFor(videoId, rendition).Replace('/', Path.DirectorySeparatorChar));

    /// <summary>
    /// Puts the version just stored in the bucket in the copy this machine keeps, while the file is still here: a new
    /// video is in the copy at once, without waiting for the nightly run. The bucket is what counts: anything that
    /// goes wrong here (no room, no permission) is logged and left for that run to put right, never an error of the
    /// upload. The file takes its place whole, in one step, so a reader never finds half of it.
    /// </summary>
    private void KeepLocalCopy(Guid videoId, VideoRendition rendition, string filePath)
    {
        if (!options.KeepLocalCopy || string.IsNullOrEmpty(options.LocalCopyPath))
        {
            return;
        }

        var destination = LocalCopyFile(videoId, rendition);
        string? partial = null;
        try
        {
            var folder = Path.GetDirectoryName(destination)!;
            Directory.CreateDirectory(folder);
            var size = new FileInfo(filePath).Length;
            var free = new DriveInfo(Path.GetFullPath(options.LocalCopyPath)).AvailableFreeSpace;
            if (free - size < options.LocalCopyMinFreeBytes)
            {
                logger?.LogWarning(
                    "Video {VideoId} {Rendition} was not put in the copy on this machine: {Free} bytes free, {Size} to copy, {Margin} to keep",
                    videoId, rendition, free, size, options.LocalCopyMinFreeBytes);
                return;
            }

            partial = Path.Combine(folder, $".{Guid.NewGuid():N}.partial");
            File.Copy(filePath, partial, overwrite: true);
            File.Move(partial, destination, overwrite: true);
            partial = null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            logger?.LogWarning(exception, "Video {VideoId} {Rendition} was not put in the copy on this machine", videoId, rendition);
        }
        finally
        {
            if (partial is not null)
            {
                try { File.Delete(partial); } catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
            }
        }
    }

    public async Task SaveRenditionAsync(
        Guid videoId, VideoRendition rendition, string filePath, CancellationToken cancellationToken)
    {
        await s3.PutObjectAsync(new PutObjectRequest
        {
            BucketName = options.Bucket,
            Key = KeyFor(videoId, rendition),
            FilePath = filePath,
            ContentType = rendition == VideoRendition.DubEs ? "audio/mp4" : "video/mp4",
            DisablePayloadSigning = !UsesHttp
        }, cancellationToken);
        KeepLocalCopy(videoId, rendition, filePath);
    }

    public Task<Uri?> GetPlaybackUrlAsync(
        Guid videoId, VideoRendition rendition, TimeSpan validFor, CancellationToken cancellationToken)
    {
        var key = KeyFor(videoId, rendition);
        var expiresAt = clock.GetUtcNow().Add(validFor);
        if (!string.IsNullOrEmpty(options.PublicBaseUrl))
        {
            return Task.FromResult<Uri?>(SignedVideoUrl.Create(options.PublicBaseUrl, options.UrlSigningKey, key, expiresAt));
        }

        var url = s3.GetPreSignedURL(new GetPreSignedUrlRequest
        {
            BucketName = options.Bucket,
            Key = key,
            Verb = HttpVerb.GET,
            Expires = expiresAt.UtcDateTime,
            Protocol = UsesHttp ? Protocol.HTTP : Protocol.HTTPS
        });
        return Task.FromResult<Uri?>(new Uri(url));
    }

    public async Task DeleteAsync(Guid videoId, CancellationToken cancellationToken)
    {
        foreach (var rendition in Enum.GetValues<VideoRendition>())
        {
            await s3.DeleteObjectAsync(options.Bucket, KeyFor(videoId, rendition), cancellationToken);
        }

        RemoveLocalCopy(videoId);
    }

    /// <summary>A video removed from the bucket leaves the copy this machine keeps too (the nightly run would remove it anyway).</summary>
    private void RemoveLocalCopy(Guid videoId)
    {
        if (!options.KeepLocalCopy || string.IsNullOrEmpty(options.LocalCopyPath))
        {
            return;
        }

        try
        {
            foreach (var rendition in Enum.GetValues<VideoRendition>())
            {
                // a version in a folder of its own (the dubbed audio) may have no folder at all: deleting it would throw
                var file = LocalCopyFile(videoId, rendition);
                if (File.Exists(file))
                {
                    File.Delete(file);
                }
            }

            var folder = Path.GetDirectoryName(LocalCopyFile(videoId, VideoRendition.Hd720))!;
            RemoveIfEmpty(Path.GetDirectoryName(LocalCopyFile(videoId, VideoRendition.DubEs))!);
            RemoveIfEmpty(folder);

            static void RemoveIfEmpty(string path)
            {
                if (Directory.Exists(path) && !Directory.EnumerateFileSystemEntries(path).Any())
                {
                    Directory.Delete(path);
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger?.LogWarning(exception, "The copy of video {VideoId} on this machine was not removed", videoId);
        }
    }
}

/// <summary>
/// The checks every upload that reaches R2 goes through (size, type, file signature), done on a temporary copy
/// so nothing is sent to the bucket before the file is known to be a video of the declared size.
/// </summary>
internal static class VideoUploadValidation
{
    private const int CopyBufferSize = 81_920;

    public static async Task<Result<StagedVideoUpload>> StageAsync(
        Guid videoId,
        Stream content,
        string contentType,
        long declaredSize,
        CancellationToken cancellationToken)
    {
        if (contentType is not ("video/mp4" or "video/webm"))
        {
            return Failure("learning.platform_course.video_type_invalid", "Envie um vídeo MP4 ou WebM.");
        }

        if (videoId == Guid.Empty ||
            declaredSize is < 1 or > PlatformCourseCatalogService.MaximumVideoSizeBytes)
        {
            return Failure("learning.platform_course.video_size_invalid", "O vídeo deve ter entre 1 byte e 2 GB.");
        }

        var tempPath = Path.Combine(Path.GetTempPath(), $"sipat-r2-{Guid.NewGuid():N}.tmp");
        var handedOver = false;
        try
        {
            var header = new byte[12];
            var headerLength = 0;
            long totalBytes = 0;
            await using (var target = new FileStream(
                tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                CopyBufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan))
            {
                var buffer = new byte[CopyBufferSize];
                while (true)
                {
                    var bytesRead = await content.ReadAsync(buffer, cancellationToken);
                    if (bytesRead == 0)
                    {
                        break;
                    }

                    totalBytes += bytesRead;
                    if (totalBytes > PlatformCourseCatalogService.MaximumVideoSizeBytes)
                    {
                        return Failure("learning.platform_course.video_size_invalid", "O vídeo excede o limite de 2 GB.");
                    }

                    var bytesToCopy = Math.Min(bytesRead, header.Length - headerLength);
                    if (bytesToCopy > 0)
                    {
                        buffer.AsSpan(0, bytesToCopy).CopyTo(header.AsSpan(headerLength));
                        headerLength += bytesToCopy;
                    }

                    await target.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
                }
            }

            if (totalBytes != declaredSize ||
                !PlatformCourseCatalogService.HasVideoSignature(header.AsSpan(0, headerLength), contentType))
            {
                return Failure(
                    "learning.platform_course.video_content_invalid",
                    "O arquivo não corresponde ao formato de vídeo informado.");
            }

            handedOver = true;
            return Result<StagedVideoUpload>.Success(new StagedVideoUpload(tempPath, totalBytes));
        }
        finally
        {
            if (!handedOver && File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    private static Result<StagedVideoUpload> Failure(string code, string message) =>
        Result<StagedVideoUpload>.Failure(new DomainError(code, message));
}

/// <summary>A validated upload waiting in a temporary file; disposing deletes the file.</summary>
internal sealed class StagedVideoUpload(string path, long sizeBytes) : IDisposable
{
    public string Path { get; } = path;

    public long SizeBytes { get; } = sizeBytes;

    public void Dispose()
    {
        if (File.Exists(Path))
        {
            File.Delete(Path);
        }
    }
}
