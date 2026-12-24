using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Videos;

/// <summary>A YouTube or Vimeo video by its link.</summary>
public sealed class RegisterExternalVideoTests
{
    private const string Link = "https://www.youtube.com/watch?v=dQw4w9WgXcQ";

    [Fact]
    public async Task A_link_becomes_a_video_with_its_audit_line()
    {
        var scene = new VideoScene();

        var video = await RegisterAsync(scene, "youtube", Link, " Altura ", 90_000);

        Assert.Equal(("Altura", VideoProvider.YouTube, "dQw4w9WgXcQ", 90_000L), (video.Value.Title, video.Value.Provider, video.Value.ExternalId, video.Value.DurationMilliseconds));
        Assert.Equal(["begin", "library:add", "audit:learning.catalog.external_video_created", "commit"], scene.Journal);
    }

    [Fact]
    public async Task The_same_link_again_is_the_same_video_and_leaves_no_other_line()
    {
        var scene = new VideoScene();
        var first = await RegisterAsync(scene, "YouTube", Link, "Altura", null);
        scene.Journal.Clear();

        var second = await RegisterAsync(scene, "YouTube", Link, "Outro nome", null);

        Assert.Equal(first.Value.Id, second.Value.Id);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task Registered_meanwhile_by_someone_else_theirs_comes_back_and_only_they_leave_the_line()
    {
        var scene = new VideoScene();
        var theirs = VideoScene.Video() with { Provider = VideoProvider.YouTube, ExternalId = "dQw4w9WgXcQ" };
        scene.Library = new FakeVideoLibrary(scene.Journal) { RegisteredMeanwhile = theirs };

        var video = await RegisterAsync(scene, "YouTube", Link, "Altura", null);

        Assert.Equal(theirs, video.Value);
        Assert.Empty(scene.Audit.Records);
    }

    [Theory]
    [InlineData("sipat", Link, "Altura", "learning.catalog.external_provider_invalid")]
    [InlineData("YouTube", "https://exemplo.com/video", "Altura", "learning.catalog.external_link_invalid")]
    [InlineData("YouTube", Link, "", "learning.platform_course.video_title_invalid")]
    public async Task What_is_not_a_known_link_with_a_name_is_refused(string provider, string url, string title, string code)
    {
        var video = await RegisterAsync(new VideoScene(), provider, url, title, null);

        Assert.Equal((code, ErrorKind.Validation), (video.Error.Code, video.Error.Kind));
    }

    private static Task<Result<PlatformCourseVideo>> RegisterAsync(VideoScene scene, string provider, string url, string title, long? duration) =>
        new RegisterExternalVideo(scene.Access, scene.Library, scene.Library, scene.Changes)
            .HandleAsync(new RegisterExternalVideoCommand(provider, url, title, duration), default);
}
