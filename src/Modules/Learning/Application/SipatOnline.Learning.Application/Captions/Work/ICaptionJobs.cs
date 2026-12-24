namespace SipatOnline.Learning.Application.Captions.Work;

/// <summary>Where the subtitles of each video are kept, and what the queue needs to know about the video itself.</summary>
public interface ICaptionJobs
{
    /// <summary>The subtitles of a video in one language; asked twice in one request, the same object.</summary>
    Task<VideoCaption?> FindAsync(Guid videoId, string language, CancellationToken cancellationToken);

    /// <summary>The subtitles of several videos in one language, with one query, by video; one that has none is left out.</summary>
    Task<IReadOnlyDictionary<Guid, VideoCaption>> FindManyAsync(
        IReadOnlyCollection<Guid> videoIds, string language, CancellationToken cancellationToken);

    /// <summary>New subtitles, kept at the next <see cref="SaveAsync"/>.</summary>
    void Add(VideoCaption caption);

    /// <summary>Keeps every change made to what was found or added.</summary>
    Task SaveAsync(CancellationToken cancellationToken);

    /// <summary>A video of ours (not a YouTube or Vimeo link) that is ready to be played.</summary>
    Task<bool> IsReadyVideoAsync(Guid videoId, CancellationToken cancellationToken);

    /// <summary>A video of ours (not a YouTube or Vimeo link), in any state.</summary>
    Task<bool> IsOwnVideoAsync(Guid videoId, CancellationToken cancellationToken);

    /// <summary>The video is still in the library (it may have been deleted during a try).</summary>
    Task<bool> VideoExistsAsync(Guid videoId, CancellationToken cancellationToken);

    /// <summary>The video has ready Portuguese subtitles to translate from.</summary>
    Task<bool> HasReadyPortugueseAsync(Guid videoId, CancellationToken cancellationToken);
}
