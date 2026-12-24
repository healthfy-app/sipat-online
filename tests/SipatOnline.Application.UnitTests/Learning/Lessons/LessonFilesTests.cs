using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Learning.Fakes.Captions;
using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Dubs;
using SipatOnline.Learning.Application.Lessons;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Pictures;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Sipats.Application.Window;

namespace SipatOnline.Application.UnitTests.Learning.Lessons;

/// <summary>The four files of a lesson: which one is given, how, and when there is none.</summary>
public sealed class LessonFilesTests
{
    private static readonly Guid Lesson = Guid.NewGuid();
    private static readonly LessonMedia Media = new(Guid.NewGuid(), "video/quicktime", HasSd480: true, HasFhd1080: false);

    [Theory]
    [InlineData(null, VideoRendition.Hd720, "video/quicktime")]
    [InlineData("720p", VideoRendition.Hd720, "video/quicktime")]
    [InlineData("480p", VideoRendition.Sd480, "video/mp4")]
    public async Task The_video_comes_as_a_link_to_the_version_asked_for(string? quality, VideoRendition rendition, string type)
    {
        var storage = new FakeVideoStorage();

        var found = await new GetLessonVideo(Access(), new VideoHandover(storage), new VideoLinkOptions()).HandleAsync(new LessonVideoQuery(Lesson, quality, ThroughServer: false), default);

        Assert.Equal((Media.VideoId, rendition, type, false), (found.Value.VideoId, found.Value.Rendition, found.Value.ContentType, found.Value.ThroughServer));
        Assert.NotNull(found.Value.Link);
        Assert.Equal((Media.VideoId, rendition, TimeSpan.FromMinutes(10)), Assert.Single(storage.Links));
    }

    [Fact]
    public async Task Asked_through_the_server_no_link_is_signed()
    {
        var storage = new FakeVideoStorage();

        var found = await new GetLessonVideo(Access(), new VideoHandover(storage), new VideoLinkOptions()).HandleAsync(new LessonVideoQuery(Lesson, null, ThroughServer: true), default);

        Assert.Null(found.Value.Link);
        Assert.True(found.Value.ThroughServer);
        Assert.Empty(storage.Links);
    }

    [Theory]
    [InlineData("1080p")]
    [InlineData("4k")]
    public async Task A_version_the_video_does_not_have_is_not_made(string quality)
    {
        var found = await new GetLessonVideo(Access(), new VideoHandover(new FakeVideoStorage()), new VideoLinkOptions()).HandleAsync(new LessonVideoQuery(Lesson, quality, false), default);

        Assert.Equal(VideoErrors.FileNotMade, found.Error);
    }

    [Fact]
    public async Task The_dub_comes_as_sound_with_a_longer_link()
    {
        var storage = new FakeVideoStorage();

        var found = await Audio(storage, dubbed: true).HandleAsync(new LessonAudioQuery(Lesson, "es", ThroughServer: false), default);

        Assert.Equal((VideoRendition.DubEs, "audio/mp4"), (found.Value.Rendition, found.Value.ContentType));
        Assert.Equal((Media.VideoId, VideoRendition.DubEs, TimeSpan.FromMinutes(30)), Assert.Single(storage.Links));
    }

    [Fact]
    public async Task The_dub_also_comes_through_the_server()
    {
        var storage = new FakeVideoStorage();

        var found = await Audio(storage, dubbed: true).HandleAsync(new LessonAudioQuery(Lesson, "es", ThroughServer: true), default);

        Assert.Equal((null, true), (found.Value.Link, found.Value.ThroughServer));
        Assert.Empty(storage.Links);
    }

    [Theory]
    [InlineData("es", false)]
    [InlineData("fr", true)]
    public async Task A_language_without_a_dub_is_not_made(string language, bool dubbed)
    {
        var found = await Audio(new FakeVideoStorage(), dubbed).HandleAsync(new LessonAudioQuery(Lesson, language, ThroughServer: false), default);

        Assert.Equal(VideoErrors.FileNotMade, found.Error);
    }

    [Theory]
    [InlineData("WEBVTT", true)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public async Task The_captions_are_the_ones_the_player_may_show(string? vtt, bool given)
    {
        var captions = new FakeCaptions();
        captions.Keep(Media.VideoId, "pt-BR", vtt: vtt);

        var found = await new GetLessonCaptions(Access(), captions).HandleAsync(new LessonCaptionsQuery(Lesson, "pt-BR"), default);

        Assert.Equal(given, found.IsSuccess);
        Assert.Equal((Media.VideoId, "pt-BR", false), captions.AskedFile);
        if (!given) Assert.Equal(VideoErrors.FileNotMade, found.Error);
    }

    [Fact]
    public async Task A_video_without_a_picture_says_so()
    {
        var pictures = new FakeVideoPictures();
        var get = new GetLessonThumbnail(Access(), pictures);

        var without = await get.HandleAsync(new LessonThumbnailQuery(Lesson), default);
        pictures.Kept[Media.VideoId] = new VideoPicture([1], "image/png");
        var with = await get.HandleAsync(new LessonThumbnailQuery(Lesson), default);

        Assert.Equal(pictures.Kept[Media.VideoId], with.Value);
        Assert.Equal(LessonMediaErrors.NoPicture, without.Error);
    }

    private static GetLessonAudio Audio(FakeVideoStorage storage, bool dubbed) =>
        new(Access(), new DubDelivery(new FakeDubs { WithSound = dubbed ? [Media.VideoId] : [] }, new VideoHandover(storage)), new VideoLinkOptions());

    private static LessonAccess Access()
    {
        var actor = new FakeCurrentActor(PlatformRoles.Participant, Guid.NewGuid().ToString());
        return new(new LearningActor(new FakeTenantContext(Guid.NewGuid()), actor), new FakeLessonMediaStore(Media),
            new TrainingWindow(new FakeCompanyAccess(), actor, TimeProvider.System));
    }
}
