namespace SipatOnline.Learning.Application.Dubs;

/// <summary>Where the dub of each video is kept, and the subtitles it is spoken from.</summary>
public interface IDubJobs
{
    /// <summary>The dub of a video in one language; asked twice in one request, the same object.</summary>
    Task<VideoDub?> FindAsync(Guid videoId, string language, CancellationToken cancellationToken);

    /// <summary>A new dub, kept at the next <see cref="SaveAsync"/>.</summary>
    void Add(VideoDub dub);

    /// <summary>Keeps every change made to what was found or added.</summary>
    Task SaveAsync(CancellationToken cancellationToken);

    /// <summary>The video is still in the library (it may have been deleted during a try).</summary>
    Task<bool> VideoExistsAsync(Guid videoId, CancellationToken cancellationToken);

    /// <summary>What the dub was asked in, and when (read on its own, not followed); null when there is none.</summary>
    Task<AskedDub?> AskedAsync(Guid videoId, string language, CancellationToken cancellationToken);

    /// <summary>True once the video has sound to play in that language (read on its own, not followed).</summary>
    Task<bool> HasAudioAsync(Guid videoId, string language, CancellationToken cancellationToken);

    /// <summary>The subtitles of the video in that language, the text the voice speaks; null when there are none.</summary>
    Task<string?> SubtitlesAsync(Guid videoId, string language, CancellationToken cancellationToken);

    /// <summary>The video has subtitles in that language to speak.</summary>
    Task<bool> HasSubtitlesAsync(Guid videoId, string language, CancellationToken cancellationToken);
}
