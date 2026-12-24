namespace SipatOnline.Learning.Application.Videos.Uploads;

/// <summary>
/// The same uploads as <see cref="IDirectVideoUploadStore"/>, at the same key, sent in parts: a lost connection costs one
/// part, not the file.
/// </summary>
public interface IChunkedVideoUploadStore
{
    bool IsEnabled { get; }

    /// <summary>Opens the upload and says its id in the bucket.</summary>
    Task<string> StartAsync(Guid videoId, string contentType, CancellationToken ct);

    /// <summary>Presigned PUTs for the given parts; the browser sends each part without headers.</summary>
    IReadOnlyList<SignedUploadPart> SignParts(Guid videoId, string uploadId, IReadOnlyList<int> partNumbers, TimeSpan validFor);

    /// <summary>The parts already in the bucket, to resume; null when the upload no longer exists.</summary>
    Task<IReadOnlyList<StoredUploadPart>?> ListPartsAsync(Guid videoId, string uploadId, CancellationToken ct);

    /// <summary>Joins the parts into the object; false when the upload no longer exists.</summary>
    Task<bool> FinishAsync(Guid videoId, string uploadId, CancellationToken ct);

    /// <summary>Drops the parts; nothing happens when the upload no longer exists.</summary>
    Task AbortAsync(Guid videoId, string uploadId, CancellationToken ct);
}
