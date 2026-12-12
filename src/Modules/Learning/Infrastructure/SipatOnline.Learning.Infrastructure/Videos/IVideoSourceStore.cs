using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Videos;

/// <summary>
/// Where the uploaded original waits until its conversion ends. The file storage keeps it in the work folder;
/// R2 keeps it in the bucket, so an instance with an ephemeral disk can convert what another instance received.
/// </summary>
public interface IVideoSourceStore
{
    /// <summary>Validates the upload and keeps it as the original of <paramref name="videoId"/>.</summary>
    Task<Result<StoredPlatformVideo>> SaveAsync(
        Guid videoId, Stream content, string contentType, long declaredSize, CancellationToken cancellationToken);

    /// <summary>Null when the source is gone. File: returns the existing path, copies nothing. R2: downloads into jobFolder/source.</summary>
    Task<string?> GetLocalCopyAsync(Guid videoId, string jobFolder, CancellationToken cancellationToken);

    /// <summary>Makes the current <paramref name="rendition"/> the original, for a video that gains a version without being re-encoded. False when it does not exist.</summary>
    Task<bool> CopyFromRenditionAsync(Guid videoId, VideoRendition rendition, CancellationToken cancellationToken);

    /// <summary>Forgets the original; nothing happens when there is none.</summary>
    Task DeleteAsync(Guid videoId, CancellationToken cancellationToken);
}
