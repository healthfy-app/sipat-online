using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Videos;

/// <summary>The original in the bucket under <c>uploads/{videoId:N}/source</c>; the work folder only ever holds scratch files.</summary>
public sealed class R2VideoSourceStore(IAmazonS3 s3, R2StorageOptions options) : IVideoSourceStore
{
    private const int CopyBufferSize = 81_920;

    public static string KeyFor(Guid videoId) => $"uploads/{videoId:N}/source";

    public async Task<Result<StoredPlatformVideo>> SaveAsync(
        Guid videoId, Stream content, string contentType, long declaredSize, CancellationToken cancellationToken)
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
            Key = KeyFor(videoId),
            FilePath = upload.Path,
            ContentType = contentType,
            // The SDK only allows unsigned payloads over HTTPS (always true for R2; HTTP is the local test MinIO).
            DisablePayloadSigning = !options.UsesHttp
        }, cancellationToken);

        return Result<StoredPlatformVideo>.Success(new StoredPlatformVideo(contentType, upload.SizeBytes));
    }

    public async Task<string?> GetLocalCopyAsync(Guid videoId, string jobFolder, CancellationToken cancellationToken)
    {
        GetObjectResponse response;
        try
        {
            response = await s3.GetObjectAsync(options.Bucket, KeyFor(videoId), cancellationToken);
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        using (response)
        {
            Directory.CreateDirectory(jobFolder);
            var path = Path.Combine(jobFolder, "source");
            await using var target = new FileStream(
                path, FileMode.Create, FileAccess.Write, FileShare.None,
                CopyBufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);
            await response.ResponseStream.CopyToAsync(target, cancellationToken);
            return path;
        }
    }

    public async Task<bool> CopyFromRenditionAsync(Guid videoId, VideoRendition rendition, CancellationToken cancellationToken)
    {
        try
        {
            await s3.CopyObjectAsync(new CopyObjectRequest
            {
                SourceBucket = options.Bucket,
                SourceKey = R2PlatformCourseVideoStorage.KeyFor(videoId, rendition),
                DestinationBucket = options.Bucket,
                DestinationKey = KeyFor(videoId)
            }, cancellationToken);
            return true;
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }
    }

    public async Task DeleteAsync(Guid videoId, CancellationToken cancellationToken) =>
        await s3.DeleteObjectAsync(options.Bucket, KeyFor(videoId), cancellationToken);
}
