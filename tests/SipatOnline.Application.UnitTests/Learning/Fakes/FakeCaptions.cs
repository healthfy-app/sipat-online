using SipatOnline.Learning.Application.Captions;
using SipatOnline.Learning.Domain.Captions;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>
/// The subtitles of the library in memory: the jobs, the queue and what the panels read of them. Every video of the test is
/// one of ours; the ones in <see cref="Ready"/> may be played.
/// </summary>
internal sealed class FakeCaptions : ICaptionJobs, ICaptionQueueStore, IVideoCaptionReads, ICaptionFileFormat
{
    private readonly Dictionary<(Guid, string), VideoCaption> kept = [];

    public HashSet<Guid> Ready { get; } = [];

    public int Saves { get; private set; }

    public bool Paused { get; private set; }

    public (Guid Video, string Language, bool IncludeDisabled)? AskedFile { get; private set; }

    public VideoCaption Keep(Guid videoId, string language, string status = CaptionStatus.Ready, string? vtt = "WEBVTT")
    {
        Ready.Add(videoId);
        return kept[(videoId, language)] = new VideoCaption(videoId, language) { Status = status, Vtt = vtt };
    }

    public Task<VideoCaption?> FindAsync(Guid videoId, string language, CancellationToken cancellationToken) =>
        Task.FromResult(kept.GetValueOrDefault((videoId, language)));

    public void Add(VideoCaption caption) => kept[(caption.VideoId, caption.Language)] = caption;

    public Task SaveAsync(CancellationToken cancellationToken)
    {
        Saves++;
        return Task.CompletedTask;
    }

    public Task<bool> IsReadyVideoAsync(Guid videoId, CancellationToken cancellationToken) => Task.FromResult(Ready.Contains(videoId));

    public Task<bool> IsOwnVideoAsync(Guid videoId, CancellationToken cancellationToken) => Task.FromResult(Ready.Contains(videoId));

    public Task<bool> VideoExistsAsync(Guid videoId, CancellationToken cancellationToken) => Task.FromResult(Ready.Contains(videoId));

    public Task<bool> HasReadyPortugueseAsync(Guid videoId, CancellationToken cancellationToken) =>
        Task.FromResult(kept.GetValueOrDefault((videoId, CaptionLanguages.Portuguese))?.FeedsTranslations == true);

    public Task<bool> IsPausedAsync(CancellationToken cancellationToken) => Task.FromResult(Paused);

    public Task SetPausedAsync(bool paused, DateTimeOffset now, CancellationToken cancellationToken)
    {
        Paused = paused;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Guid>> WithoutTranslationAsync(string language, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Guid>>(kept.Values.Where(caption => caption.FeedsTranslations && !kept.ContainsKey((caption.VideoId, language)))
            .Select(caption => caption.VideoId).ToArray());

    /// <summary>The file with a cue is one with an arrow; it comes back with its own first line.</summary>
    public string? Normalize(string vtt) => vtt.Contains("-->", StringComparison.Ordinal) ? "WEBVTT\n" + vtt : null;

    public Task<string?> VttAsync(Guid videoId, string language, bool includeDisabled, CancellationToken cancellationToken)
    {
        AskedFile = (videoId, language, includeDisabled);
        return Task.FromResult(kept.GetValueOrDefault((videoId, language))?.Vtt);
    }

    public Task<VideoCaptionState> StateAsync(Guid videoId, CancellationToken cancellationToken) =>
        Task.FromResult(new VideoCaptionState(kept.GetValueOrDefault((videoId, CaptionLanguages.Portuguese))?.Status ?? "None", true, null, null, true, [], []));

    public Task<VideoCaptionProgress> ProgressAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new VideoCaptionProgress(true, true, Paused, Ready.Count, 0, 0, 0, 0, 0, null, null, null, null, []));

    public Task<IReadOnlyList<VideoCaptionItem>> ListAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<VideoCaptionItem>>([]);

    public Task<CaptionJob?> NextTranslationAsync(DateTimeOffset retryBefore, int maximumAttempts, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<Guid?> NextAskedAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<Guid?> NextUncaptionedAsync(DateTimeOffset retryBefore, int maximumAttempts, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<FrontJob?> FrontAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<IReadOnlyList<Guid>> SignedWordByWordAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
}
