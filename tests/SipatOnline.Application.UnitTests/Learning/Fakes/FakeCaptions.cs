using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Learning.Application.Captions;
using SipatOnline.Learning.Domain.Captions;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>
/// The subtitles of the library in memory: the jobs, the queue and the rows the panels read. Every video of the test is
/// one of ours; the ones in <see cref="Ready"/> may be played.
/// </summary>
internal sealed class FakeCaptions : ICaptionJobs, ICaptionQueueStore, IVideoCaptionRows
{
    private static readonly CaptionQueueSettings Settings = new(true, TimeSpan.FromHours(1), 3, true, []);

    private readonly Dictionary<(Guid, string), VideoCaption> kept = [];
    private readonly VideoCaptionActivity idle = new();

    public HashSet<Guid> Ready { get; } = [];

    /// <summary>What the panels show of these rows, with nothing being made.</summary>
    public CaptionStates States => new(this, Settings, idle);

    /// <summary>The numbers of these rows, with nothing being made.</summary>
    public LibraryCaptionProgress Progress => new(this, this, Settings, idle, new FixedClock(DateTimeOffset.UnixEpoch));

    public int Saves { get; private set; }

    /// <summary>How many times several videos were read at once.</summary>
    public int BulkReads { get; private set; }

    public bool Paused { get; private set; }

    public (Guid Video, string Language, bool IncludeDisabled)? AskedFile { get; private set; }

    public VideoCaption Keep(Guid videoId, string language, string status = CaptionStatus.Ready, string? vtt = "WEBVTT")
    {
        Ready.Add(videoId);
        return kept[(videoId, language)] = new VideoCaption(videoId, language) { Status = status, Vtt = vtt };
    }

    public Task<VideoCaption?> FindAsync(Guid videoId, string language, CancellationToken cancellationToken) =>
        Task.FromResult(kept.GetValueOrDefault((videoId, language)));

    public Task<IReadOnlyDictionary<Guid, VideoCaption>> FindManyAsync(
        IReadOnlyCollection<Guid> videoIds, string language, CancellationToken cancellationToken)
    {
        BulkReads++;
        return Task.FromResult<IReadOnlyDictionary<Guid, VideoCaption>>(videoIds.Where(id => kept.ContainsKey((id, language)))
            .ToDictionary(id => id, id => kept[(id, language)]));
    }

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

    public Task<string?> VttAsync(Guid videoId, string language, bool includeDisabled, CancellationToken cancellationToken)
    {
        AskedFile = (videoId, language, includeDisabled);
        return Task.FromResult(kept.GetValueOrDefault((videoId, language))?.Vtt);
    }

    public Task<IReadOnlyList<CaptionRow>> OfVideoAsync(Guid videoId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CaptionRow>>(kept.Values.Where(caption => caption.VideoId == videoId)
            .Select(caption => new CaptionRow(caption.Language, caption.Status, caption.Vtt is not null, caption.Error, caption.UpdatedAt, caption.Revised, caption.Engine))
            .ToArray());

    public Task<IReadOnlyList<DubRow>> DubsOfVideoAsync(Guid videoId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<DubRow>>([]);

    public Task<IReadOnlyList<LibraryCaptionRow>> LibraryAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<CaptionCounts> CountsAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new CaptionCounts(Ready.Count, 0, kept.Values.GroupBy(caption => (caption.Language, caption.Status))
            .Select(group => new CaptionCount(group.Key.Language, group.Key.Status, group.Count())).ToArray()));

    public Task<string?> TitleAsync(Guid videoId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<CaptionJob?> NextTranslationAsync(DateTimeOffset retryBefore, int maximumAttempts, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<Guid?> NextAskedAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<Guid?> NextUncaptionedAsync(DateTimeOffset retryBefore, int maximumAttempts, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<FrontJob?> FrontAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

    /// <summary>The videos whose Libras was signed word by word.</summary>
    public List<Guid> WordByWord { get; } = [];

    public Task<IReadOnlyList<Guid>> SignedWordByWordAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Guid>>(WordByWord);
}
