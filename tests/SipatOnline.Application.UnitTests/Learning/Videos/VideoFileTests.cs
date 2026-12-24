using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Playing;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Videos;

/// <summary>The preview of a video of the library.</summary>
public sealed class VideoFileTests
{
    [Theory]
    [InlineData(null, false, false, VideoRendition.Hd720)]
    [InlineData("480p", true, false, VideoRendition.Sd480)]
    [InlineData("480p", false, false, VideoRendition.Hd720)]
    [InlineData("1080p", false, true, VideoRendition.Fhd1080)]
    [InlineData("1080p", false, false, VideoRendition.Hd720)]
    public async Task A_version_the_video_does_not_have_comes_as_its_720p(string? quality, bool has480, bool has1080, VideoRendition given)
    {
        var scene = new VideoScene();
        var video = scene.Keep(VideoScene.Video() with { HasSd480 = has480, HasFhd1080 = has1080 });

        var file = await FileAsync(scene, new GetVideoFileQuery(video.Id, quality, ThroughServer: false));

        Assert.Equal(given, file.Value.Rendition);
        Assert.Equal((video.Id, given, TimeSpan.FromMinutes(10)), Assert.Single(scene.Storage.Links));
    }

    [Fact]
    public async Task Through_the_server_no_link_is_signed()
    {
        var scene = new VideoScene();
        var video = scene.Keep(VideoScene.Video());

        var file = await FileAsync(scene, new GetVideoFileQuery(video.Id, null, ThroughServer: true));

        Assert.Equal((null, true), (file.Value.Link, file.Value.ThroughServer));
        Assert.Empty(scene.Storage.Links);
    }

    [Fact]
    public async Task A_video_that_cannot_be_watched_says_why()
    {
        var scene = new VideoScene();
        var link = scene.Keep(VideoScene.Video() with { Provider = VideoProvider.YouTube, ExternalId = "abc" });

        foreach (var (status, error) in new[]
        {
            (PlatformVideoStatus.Processing, VideoErrors.Processing),
            (PlatformVideoStatus.Failed, VideoErrors.Failed),
            (PlatformVideoStatus.Uploading, VideoErrors.Uploading)
        })
        {
            Assert.Equal(error, (await FileAsync(scene, new GetVideoFileQuery(scene.Keep(VideoScene.Video(status)).Id, null, false))).Error);
        }

        Assert.Equal(VideoErrors.NotFound, (await FileAsync(scene, new GetVideoFileQuery(link.Id, null, false))).Error);
        Assert.Equal(VideoErrors.NotFound, (await FileAsync(scene, new GetVideoFileQuery(Guid.NewGuid(), null, false))).Error);
        Assert.Equal(VideoErrors.FileNotMade, (await FileAsync(scene, new GetVideoFileQuery(Guid.NewGuid(), "4k", false))).Error);
    }

    [Fact]
    public async Task A_company_watches_only_the_video_it_was_let_in_to()
    {
        var scene = new VideoScene(Guid.NewGuid());
        var (one, other) = (scene.Keep(VideoScene.Video()), scene.Keep(VideoScene.Video()));
        scene.Grant.Grant(CatalogPermission.WatchVideo, one.Id);

        Assert.True((await FileAsync(scene, new GetVideoFileQuery(one.Id, null, false))).IsSuccess);
        Assert.Equal(CatalogErrors.Forbidden, (await FileAsync(scene, new GetVideoFileQuery(other.Id, null, false))).Error);
    }

    private static Task<Result<VideoDelivery>> FileAsync(VideoScene scene, GetVideoFileQuery query) =>
        new GetVideoFile(scene.Access, scene.Library, new VideoHandover(scene.Storage), scene.Links).HandleAsync(query, default);
}
