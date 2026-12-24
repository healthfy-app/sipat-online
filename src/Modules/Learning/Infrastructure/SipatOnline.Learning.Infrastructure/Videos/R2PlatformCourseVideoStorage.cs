using System.Net;
using System.Net.Http.Headers;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Logging;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Playing;

namespace SipatOnline.Learning.Infrastructure.Videos;

public sealed class R2PlatformCourseVideoStorage(
    IAmazonS3 s3,
    R2StorageOptions options,
    TimeProvider clock,
    ILogger<R2PlatformCourseVideoStorage>? logger = null) : IPlatformCourseVideoStorage
{
    private readonly LocalVideoCopy copy = new(options, logger);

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
        var staged = await VideoUploadValidation.StageAsync(videoId, content, contentType, declaredSize, Path.GetTempPath(), cancellationToken);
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
        if (copy.Open(videoId, rendition) is { } kept)
        {
            return await StretchStream.OfAsync(kept, from, to, localCopy: true);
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
        await copy.KeepAsync(videoId, rendition, filePath, cancellationToken);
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

        copy.Remove(videoId);
    }
}
