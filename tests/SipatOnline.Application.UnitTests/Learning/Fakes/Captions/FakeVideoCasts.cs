using SipatOnline.Learning.Application.Dubs;
using SipatOnline.Learning.Domain.Dubs;

namespace SipatOnline.Application.UnitTests.Learning.Fakes.Captions;

/// <summary>The people of the videos in memory. What is saved goes to the journal.</summary>
internal sealed class FakeVideoCasts(List<string>? journal = null) : IVideoCasts
{
    public Dictionary<Guid, VideoCast> Kept { get; } = [];

    public Task<VideoCast?> FindAsync(Guid videoId, CancellationToken cancellationToken) => Task.FromResult(Kept.GetValueOrDefault(videoId));

    public Task KeepAsync(VideoCast cast, CancellationToken cancellationToken)
    {
        journal?.Add("cast:save");
        Kept[cast.VideoId] = cast;
        return Task.CompletedTask;
    }
}
