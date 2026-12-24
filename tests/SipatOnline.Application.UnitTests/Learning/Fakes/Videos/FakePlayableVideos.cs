using SipatOnline.Learning.Application.Playback;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Fakes.Videos;

/// <summary>The videos of a library, and the languages they all have.</summary>
internal sealed class FakePlayableVideos(params PlayableVideo[] videos) : IPlayableVideos
{
    public Dictionary<(VideoProvider Provider, string ExternalId), PlayableVideo> External { get; } = [];

    public VideoLanguages Languages { get; set; } = new([], []);

    public Task<PlayableVideo?> FindAsync(Guid videoId, CancellationToken cancellationToken) =>
        Task.FromResult(videos.FirstOrDefault(video => video.Id == videoId));

    public Task<PlayableVideo?> FindExternalAsync(VideoProvider provider, string externalId, CancellationToken cancellationToken) =>
        Task.FromResult(External.GetValueOrDefault((provider, externalId)));

    public Task<VideoLanguages> LanguagesAsync(Guid videoId, CancellationToken cancellationToken) => Task.FromResult(Languages);
}
