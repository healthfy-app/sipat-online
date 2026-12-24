using SipatOnline.Learning.Application.Playback;
using SipatOnline.Learning.Domain.Progress;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The playback sessions opened, and the ones written again.</summary>
internal sealed class FakePlaybackGrants : IPlaybackGrants
{
    public List<PlaybackGrant> Opened { get; } = [];

    public List<PlaybackGrant> Saved { get; } = [];

    public Task AddAsync(PlaybackGrant grant, CancellationToken cancellationToken)
    {
        Opened.Add(grant);
        return Task.CompletedTask;
    }

    public Task<PlaybackGrant?> HoldAsync(Guid sessionId, CancellationToken cancellationToken) =>
        Task.FromResult(Opened.Find(grant => grant.Id == sessionId));

    public void Save(PlaybackGrant grant) => Saved.Add(grant);
}
