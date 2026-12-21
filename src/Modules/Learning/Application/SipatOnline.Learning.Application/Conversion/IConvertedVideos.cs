namespace SipatOnline.Learning.Application.Conversion;

/// <summary>The library row of a video, as a conversion reads and writes it.</summary>
public interface IConvertedVideos
{
    /// <summary>Whether the video is already ready (online); null when it was deleted.</summary>
    Task<bool?> IsReadyAsync(Guid videoId, CancellationToken cancellationToken);

    /// <summary>The video has its 480p now; the 720p, its size and its type stay exactly as they were. False when it is gone.</summary>
    Task<bool> AddSd480Async(Guid videoId, CancellationToken cancellationToken);

    /// <summary>A new upload is ready, as mp4, with what it became. False when it is gone.</summary>
    Task<bool> MarkConvertedAsync(Guid videoId, ConvertedVideo video, CancellationToken cancellationToken);

    /// <summary>The frame becomes the video's picture, only when nobody chose one.</summary>
    Task SetPosterIfNoneAsync(Guid videoId, byte[] poster, DateTimeOffset at, CancellationToken cancellationToken);

    /// <summary>A new upload (still processing) fails with <paramref name="error"/>; a video already ready is left as it was.</summary>
    Task FailUploadAsync(Guid videoId, string error, CancellationToken cancellationToken);
}
