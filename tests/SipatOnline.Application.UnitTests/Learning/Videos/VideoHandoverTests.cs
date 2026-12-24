using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Playing;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Videos;

/// <summary>A file of a video the API hands over itself, because the storage has no links to give or the player does not reach it.</summary>
public sealed class VideoHandoverTests
{
    private readonly Guid video = Guid.NewGuid();
    private readonly FakeVideoStorage storage = new(givesLinks: false);

    [Fact]
    public async Task A_storage_with_no_links_is_not_a_player_asking_through_the_server()
    {
        var file = await GiveAsync(throughServer: false);

        Assert.Equal((null, false), (file.Link, file.ThroughServer));
        Assert.Single(storage.Links);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(10L, 49L)]
    public async Task What_opens_is_that_file_at_the_stretch_asked_for(long? from, long? to)
    {
        var file = await GiveAsync(throughServer: true);
        // nothing is read from the storage before someone asks
        Assert.Empty(storage.Opened);

        await using var stretch = await file.Open(from, to, default);

        Assert.Equal((video, VideoRendition.Sd480, from, to), Assert.Single(storage.Opened));
        Assert.Equal((from ?? 0, to ?? 99, 100), (stretch!.From, stretch.To, stretch.TotalLength));
    }

    private Task<VideoDelivery> GiveAsync(bool throughServer) =>
        new VideoHandover(storage).OfAsync(video, VideoRendition.Sd480, "video/quicktime", TimeSpan.FromMinutes(10), throughServer, default);
}
