using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Videos.Uploads;

/// <summary>The upload in parts a request is about: whoever asks may send videos, and it is one the bucket can have.</summary>
public sealed class ChunkedUploads(CatalogAccess access, IChunkedVideoUploadStore bucket)
{
    private const int MaximumUploadIdLength = 1024;

    /// <summary>The id of the upload in the bucket, once checked.</summary>
    public Result<string> Of(Guid videoId, string? uploadId, Guid? ownerId)
    {
        var permission = access.Allowed(CatalogPermission.SendVideos, ownerId);
        if (!permission.IsSuccess) return permission.Error;
        return !bucket.IsEnabled || videoId == Guid.Empty || string.IsNullOrWhiteSpace(uploadId) || uploadId.Length > MaximumUploadIdLength
            ? VideoErrors.UploadNotFound
            : Result<string>.Success(uploadId);
    }
}
