namespace SipatOnline.Learning.Application.Videos.Uploads;

/// <summary>
/// Uploads that go from the browser straight to the bucket, at the key the conversion reads the original from.
/// Disabled with the file storage or while the bucket has no CORS rule for the web origin.
/// </summary>
public interface IDirectVideoUploadStore
{
    bool IsEnabled { get; }

    Task<DirectUploadTicket> CreateAsync(Guid videoId, string contentType, TimeSpan validFor, CancellationToken ct);

    /// <summary>Null when nothing was uploaded for <paramref name="videoId"/>.</summary>
    Task<UploadedObject?> InspectAsync(Guid videoId, CancellationToken ct);

    /// <summary>With conversion off: makes a copy of the upload the 720p version. The upload stays until it is deleted.</summary>
    Task PromoteAsync(Guid videoId, string contentType, CancellationToken ct);

    /// <summary>Removes the upload; nothing happens when there is none.</summary>
    Task DeleteAsync(Guid videoId, CancellationToken ct);
}
