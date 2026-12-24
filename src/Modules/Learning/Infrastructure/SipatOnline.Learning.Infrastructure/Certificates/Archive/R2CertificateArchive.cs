using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using SipatOnline.Learning.Application.Certificates.Archive;

namespace SipatOnline.Learning.Infrastructure.Certificates.Archive;

/// <summary>The certificates in the same R2 bucket as the videos, under <c>certificados/</c>. The bucket is private: they
/// leave it only through the API, which checks who is asking.</summary>
public sealed class R2CertificateArchive(IAmazonS3 s3, R2StorageOptions options) : ICertificateArchive
{
    public bool IsAvailable => true;

    public async Task SaveAsync(string key, byte[] document, CancellationToken token)
    {
        using var content = new MemoryStream(document, writable: false);
        await s3.PutObjectAsync(new PutObjectRequest
        {
            BucketName = options.Bucket,
            Key = key,
            InputStream = content,
            ContentType = "application/pdf",
            // the SDK only allows unsigned payloads over HTTPS (always true for R2; HTTP is the local test MinIO)
            DisablePayloadSigning = !options.UsesHttp
        }, token);
    }

    public async Task<Stream?> OpenReadAsync(string key, CancellationToken token)
    {
        try
        {
            var response = await s3.GetObjectAsync(options.Bucket, key, token);
            return response.ResponseStream;
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<bool> MoveAsync(string from, string to, CancellationToken token)
    {
        try
        {
            await s3.CopyObjectAsync(new CopyObjectRequest
            {
                SourceBucket = options.Bucket,
                SourceKey = from,
                DestinationBucket = options.Bucket,
                DestinationKey = to
            }, token);
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }

        await s3.DeleteObjectAsync(options.Bucket, from, token);
        return true;
    }
}
