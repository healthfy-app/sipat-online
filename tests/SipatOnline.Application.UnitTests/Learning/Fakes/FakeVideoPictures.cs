using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The pictures of the videos in memory.</summary>
internal sealed class FakeVideoPictures : IVideoPictureStore
{
    public Dictionary<Guid, VideoPicture> Kept { get; } = [];

    public Task<VideoPicture?> FindAsync(Guid videoId, CancellationToken cancellationToken) => Task.FromResult(Kept.GetValueOrDefault(videoId));

    public Task SetAsync(Guid videoId, VideoPicture picture, DateTimeOffset at, CancellationToken cancellationToken)
    {
        Kept[videoId] = picture;
        return Task.CompletedTask;
    }

    public Task RemoveAsync(Guid videoId, CancellationToken cancellationToken)
    {
        Kept.Remove(videoId);
        return Task.CompletedTask;
    }
}
