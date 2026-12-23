using SipatOnline.Learning.Application.Dubs;
using SipatOnline.Learning.Domain.Captions;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The dubs in memory; a video has sound, or subtitles to speak, when it is said here.</summary>
internal sealed class FakeDubs : IDubJobs
{
    public Dictionary<(Guid Video, string Language), VideoDub> Kept { get; } = [];

    public HashSet<Guid> WithSound { get; init; } = [];

    public HashSet<Guid> WithSubtitles { get; init; } = [];

    public Task<bool> HasAudioAsync(Guid videoId, string language, CancellationToken cancellationToken) => Task.FromResult(WithSound.Contains(videoId));

    public Task<bool> HasSubtitlesAsync(Guid videoId, string language, CancellationToken cancellationToken) =>
        Task.FromResult(WithSubtitles.Contains(videoId));

    public Task<VideoDub?> FindAsync(Guid videoId, string language, CancellationToken cancellationToken) =>
        Task.FromResult(Kept.GetValueOrDefault((videoId, language)));

    public void Add(VideoDub dub) => Kept[(dub.VideoId, dub.Language)] = dub;

    public Task SaveAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<string?> AskedVoiceAsync(Guid videoId, string language, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<string?> SubtitlesAsync(Guid videoId, string language, CancellationToken cancellationToken) => throw new NotSupportedException();
}
