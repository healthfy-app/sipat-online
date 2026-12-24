using SipatOnline.Learning.Application.Captions.Work;
using SipatOnline.Learning.Application.Dubs;
using SipatOnline.Learning.Domain.Dubs;

namespace SipatOnline.Application.UnitTests.Learning.Fakes.Captions;

/// <summary>
/// The dubs in memory; a video has sound, or subtitles to speak, when it is said here, and what waits in the queue is what
/// the test puts there. What is saved goes to the journal.
/// </summary>
internal sealed class FakeDubs(List<string>? journal = null) : IDubJobs, IDubQueueStore
{
    public Dictionary<(Guid Video, string Language), VideoDub> Kept { get; } = [];

    public HashSet<Guid> WithSound { get; init; } = [];

    public HashSet<Guid> WithSubtitles { get; init; } = [];

    /// <summary>The file with the text to speak, of the videos that have one.</summary>
    public Dictionary<(Guid Video, string Language), string> Subtitles { get; } = [];

    /// <summary>The dub put at the front of the queue first.</summary>
    public FrontJob? Front { get; set; }

    /// <summary>The dub waiting longest.</summary>
    public CaptionJob? Waiting { get; set; }

    /// <summary>What a failed try needs to be made again, as the queue asked: to have failed before this, and fewer times than this.</summary>
    public (DateTimeOffset FailedBefore, int Tries) Retry { get; private set; }

    /// <summary>The videos deleted, with every dub they had.</summary>
    public HashSet<Guid> Deleted { get; } = [];

    public VideoDub Keep(Guid videoId, string language, string status, string voice, string? speaker = null) =>
        Kept[(videoId, language)] = VideoDub.Kept(
            videoId, language, new KeptDub(status, Error: null, Attempts: 0, speaker, voice, Characters: 0, UpdatedAt: default, PrioritizedAt: null));

    /// <summary>The video leaves the library, with its dubs.</summary>
    public void Delete(Guid videoId)
    {
        Deleted.Add(videoId);
        foreach (var key in Kept.Keys.Where(key => key.Video == videoId).ToArray()) Kept.Remove(key);
    }

    public Task<bool> VideoExistsAsync(Guid videoId, CancellationToken cancellationToken) => Task.FromResult(!Deleted.Contains(videoId));

    public Task<bool> HasAudioAsync(Guid videoId, string language, CancellationToken cancellationToken) => Task.FromResult(WithSound.Contains(videoId));

    public Task<bool> HasSubtitlesAsync(Guid videoId, string language, CancellationToken cancellationToken) =>
        Task.FromResult(WithSubtitles.Contains(videoId));

    public Task<VideoDub?> FindAsync(Guid videoId, string language, CancellationToken cancellationToken) =>
        Task.FromResult(Kept.GetValueOrDefault((videoId, language)));

    public void Add(VideoDub dub) => Kept[(dub.VideoId, dub.Language)] = dub;

    public Task SaveAsync(CancellationToken cancellationToken)
    {
        journal?.Add("dubs:save");
        return Task.CompletedTask;
    }

    public Task<AskedDub?> AskedAsync(Guid videoId, string language, CancellationToken cancellationToken) =>
        Task.FromResult(Kept.TryGetValue((videoId, language), out var dub) ? new AskedDub(DubVoices.Kept(dub.Voice), dub.UpdatedAt) : null);

    public Task<string?> SubtitlesAsync(Guid videoId, string language, CancellationToken cancellationToken) =>
        Task.FromResult(Subtitles.GetValueOrDefault((videoId, language)));

    public Task<CaptionJob?> NextAsync(DateTimeOffset retryBefore, int maximumAttempts, CancellationToken cancellationToken)
    {
        Retry = (retryBefore, maximumAttempts);
        return Task.FromResult(Waiting);
    }

    public Task<FrontJob?> FrontAsync(CancellationToken cancellationToken) => Task.FromResult(Front);
}
