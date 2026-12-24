using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Learning.Application.Captions;
using SipatOnline.Learning.Application.Captions.Work;
using SipatOnline.Learning.Application.Dubs;
using SipatOnline.Learning.Domain.Captions;

namespace SipatOnline.Application.UnitTests.Learning.Fakes.Captions;

/// <summary>
/// The subtitles of the library in memory: the jobs, the queue and the rows the panels read. Every video of the test is
/// one of ours; the ones in <see cref="Ready"/> may be played. What waits in the queue is what the test puts there. What is
/// saved goes to the journal.
/// </summary>
internal sealed class FakeCaptions(List<string>? journal = null) : ICaptionJobs, ICaptionQueueStore, IVideoCaptionRows
{
    private static readonly CaptionQueueSettings Settings = new(true, TimeSpan.FromHours(1), 3, true, []);

    private readonly Dictionary<(Guid, string), VideoCaption> kept = [];
    private readonly VideoCaptionActivity idle = new();

    public HashSet<Guid> Ready { get; } = [];

    /// <summary>The people of the videos the panels show.</summary>
    public IVideoCasts Casts { get; init; } = new FakeVideoCasts();

    /// <summary>What the panels show of these rows, with nothing being made.</summary>
    public CaptionStates States => new(this, Casts, Settings, idle);

    /// <summary>The numbers of these rows, with nothing being made.</summary>
    public LibraryCaptionProgress Progress => new(this, this, Settings, idle, new FixedClock(DateTimeOffset.UnixEpoch));

    /// <summary>How many times several videos were read at once.</summary>
    public int BulkReads { get; private set; }

    public bool Paused { get; private set; }

    public (Guid Video, string Language, bool IncludeDisabled)? AskedFile { get; private set; }

    public Dictionary<Guid, string> Titles { get; } = [];

    /// <summary>The dub of each video that has one.</summary>
    public Dictionary<Guid, DubRow> Dubs { get; } = [];

    /// <summary>What was put at the front of the queue first.</summary>
    public FrontJob? Front { get; set; }

    /// <summary>The translation waiting longest.</summary>
    public CaptionJob? Translation { get; set; }

    /// <summary>The video whose subtitles were asked for by hand first.</summary>
    public Guid? Asked { get; set; }

    /// <summary>The newest video nobody made subtitles for.</summary>
    public Guid? Uncaptioned { get; set; }

    /// <summary>What a failed try needs to be made again, as the queue asked: to have failed before this, and fewer times than this.</summary>
    public (DateTimeOffset FailedBefore, int Tries) Retry { get; private set; }

    public VideoCaption Keep(
        Guid videoId, string language, string status = CaptionStatus.Ready, string? vtt = "WEBVTT", int attempts = 0, bool revised = false)
    {
        Ready.Add(videoId);
        return kept[(videoId, language)] = VideoCaption.Kept(
            videoId, language, new KeptCaption(status, vtt, Error: null, attempts, Engine: null, revised, UpdatedAt: default, PrioritizedAt: null));
    }

    /// <summary>The video leaves the library, with every subtitle it had.</summary>
    public void Delete(Guid videoId)
    {
        Ready.Remove(videoId);
        foreach (var key in kept.Keys.Where(key => key.Item1 == videoId).ToArray()) kept.Remove(key);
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
        journal?.Add("captions:save");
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
        journal?.Add("captions:pause");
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
        Task.FromResult<IReadOnlyList<DubRow>>(Dubs.TryGetValue(videoId, out var dub) ? [dub] : []);

    public Task<IReadOnlyList<LibraryCaptionRow>> LibraryAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<LibraryCaptionRow>>(Ready.Select(id => (Id: id, Caption: kept.GetValueOrDefault((id, CaptionLanguages.Portuguese))))
            .Select(video => new LibraryCaptionRow(
                video.Id, Titles[video.Id], 60_000, video.Caption?.Status, video.Caption?.Error, video.Caption?.Attempts ?? 0, video.Caption?.UpdatedAt))
            .ToArray());

    public Task<CaptionCounts> CountsAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new CaptionCounts(
            Ready.Count,
            kept.Values.Count(caption => caption is { Language: CaptionLanguages.Portuguese, Status: CaptionStatus.Queued }),
            kept.Values.GroupBy(caption => (caption.Language, caption.Status))
                .Select(group => new CaptionCount(group.Key.Language, group.Key.Status, group.Count())).ToArray()));

    public Task<string?> TitleAsync(Guid videoId, CancellationToken cancellationToken) => Task.FromResult(Titles.GetValueOrDefault(videoId));

    public Task<CaptionJob?> NextTranslationAsync(DateTimeOffset retryBefore, int maximumAttempts, CancellationToken cancellationToken)
    {
        Retry = (retryBefore, maximumAttempts);
        return Task.FromResult(Translation);
    }

    public Task<Guid?> NextAskedAsync(CancellationToken cancellationToken) => Task.FromResult(Asked);

    public Task<Guid?> NextUncaptionedAsync(DateTimeOffset retryBefore, int maximumAttempts, CancellationToken cancellationToken)
    {
        Retry = (retryBefore, maximumAttempts);
        return Task.FromResult(Uncaptioned);
    }

    public Task<FrontJob?> FrontAsync(CancellationToken cancellationToken) => Task.FromResult(Front);

    /// <summary>The videos whose Libras was signed word by word.</summary>
    public List<Guid> WordByWord { get; } = [];

    public Task<IReadOnlyList<Guid>> SignedWordByWordAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Guid>>(WordByWord);
}
