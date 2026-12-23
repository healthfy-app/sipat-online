using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Catalog;

public interface IPlatformCourseVideoStorage
{
    /// <summary>Validates and stores the uploaded file as the 720p version.</summary>
    Task<Result<StoredPlatformVideo>> SaveAsync(
        Guid videoId,
        Stream content,
        string contentType,
        long declaredSize,
        CancellationToken cancellationToken);

    /// <summary>Stores an already converted mp4 as the given version, without size checks.</summary>
    Task SaveRenditionAsync(
        Guid videoId,
        VideoRendition rendition,
        string filePath,
        CancellationToken cancellationToken);

    Task<Stream?> OpenReadAsync(Guid videoId, VideoRendition rendition, CancellationToken cancellationToken);

    /// <summary>
    /// A stretch of the file, for the API to hand over itself. <paramref name="from"/> null is the whole file,
    /// <paramref name="to"/> null goes up to the end (one beyond the end is trimmed). Null when there is no such file.
    /// </summary>
    /// <exception cref="VideoRangeNotSatisfiableException">The stretch starts at or beyond the end of the file.</exception>
    Task<VideoByteRange?> OpenRangeAsync(
        Guid videoId, VideoRendition rendition, long? from, long? to, CancellationToken cancellationToken);

    /// <summary>
    /// Where the links of <see cref="GetPlaybackUrlAsync"/> point (scheme and host), for the browser to find out early
    /// whether its network reaches it. Null when the files are served by the API.
    /// </summary>
    Uri? PlaybackOrigin { get; }

    /// <summary>A time-limited direct URL for the file, or null when the file is served by the API.</summary>
    Task<Uri?> GetPlaybackUrlAsync(
        Guid videoId,
        VideoRendition rendition,
        TimeSpan validFor,
        CancellationToken cancellationToken);

    /// <summary>Deletes every version of the video.</summary>
    Task DeleteAsync(Guid videoId, CancellationToken cancellationToken);
}

/// <summary>The stretch asked for starts at or beyond the end of the file. <see cref="TotalLength"/> is the size of the file, when the storage tells it.</summary>
public sealed class VideoRangeNotSatisfiableException(long? totalLength)
    : Exception("A faixa pedida começa depois do fim do arquivo.")
{
    public long? TotalLength { get; } = totalLength;
}

/// <summary>A stretch of a video file. <paramref name="To"/> is inclusive. Disposing it ends the read at the storage.</summary>
public sealed record VideoByteRange(Stream Content, long From, long To, long TotalLength, IDisposable? Owner = null) : IAsyncDisposable
{
    public long Length => To - From + 1;

    /// <summary>True when it comes from the copy this machine keeps of the storage, not from the storage itself.</summary>
    public bool FromLocalCopy { get; init; }

    public async ValueTask DisposeAsync()
    {
        await Content.DisposeAsync();
        Owner?.Dispose();
    }
}
