using SipatOnline.Learning.Application.Videos.Pictures;

namespace SipatOnline.Application.UnitTests.Learning.Fakes.Videos;

/// <summary>The pictures of the videos in memory; every change goes to the journal.</summary>
internal sealed class FakeVideoPictures(List<string>? journal = null) : IVideoPictureStore
{
    public Dictionary<Guid, VideoPicture> Kept { get; } = [];

    public Task<VideoPicture?> FindAsync(Guid videoId, CancellationToken cancellationToken) => Task.FromResult(Kept.GetValueOrDefault(videoId));

    public Task SetAsync(Guid videoId, VideoPicture picture, DateTimeOffset at, CancellationToken cancellationToken)
    {
        journal?.Add("video:picture");
        Kept[videoId] = picture;
        return Task.CompletedTask;
    }

    public Task RemoveAsync(Guid videoId, CancellationToken cancellationToken)
    {
        journal?.Add("video:no-picture");
        Kept.Remove(videoId);
        return Task.CompletedTask;
    }
}
