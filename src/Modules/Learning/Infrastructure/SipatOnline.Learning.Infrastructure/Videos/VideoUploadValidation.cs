using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.Logging;
using Amazon.S3;
using Amazon.S3.Model;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Videos;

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
            return VideoErrors.TypeInvalid;
        }

        if (videoId == Guid.Empty ||
            declaredSize is < 1 or > VideoUploadRules.MaximumSizeBytes)
        {
            return VideoErrors.SizeInvalid;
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
                    if (totalBytes > VideoUploadRules.MaximumSizeBytes)
                    {
                        return VideoErrors.TooLong;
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
                !VideoUploadRules.HasSignature(header.AsSpan(0, headerLength), contentType))
            {
                return VideoErrors.ContentInvalid;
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
}
