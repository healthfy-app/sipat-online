namespace SipatOnline.Learning.Application.Captions;

/// <summary>What the panels and the player read of the subtitles: one video, the file, the library's list and its progress.</summary>
public interface IVideoCaptionReads
{
    /// <summary>
    /// The WebVTT of a video in one language, or null while it has none. Subtitles turned off count as none, unless
    /// <paramref name="includeDisabled"/> (the operation downloading the file).
    /// </summary>
    Task<string?> VttAsync(Guid videoId, string language, bool includeDisabled, CancellationToken cancellationToken);

    /// <summary>Where one video stands: its subtitles (if any), waiting, being made now, or why they failed.</summary>
    Task<VideoCaptionState> StateAsync(Guid videoId, CancellationToken cancellationToken);

    /// <summary>Every video of the library the queue covers, with where its subtitles stand and why they failed.</summary>
    Task<IReadOnlyList<VideoCaptionItem>> ListAsync(CancellationToken cancellationToken);

    /// <summary>How far the whole library is.</summary>
    Task<VideoCaptionProgress> ProgressAsync(CancellationToken cancellationToken);
}
