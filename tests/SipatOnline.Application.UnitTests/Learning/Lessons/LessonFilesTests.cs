using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Learning.Application.Captions;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Dubs;
using SipatOnline.Learning.Application.Lessons;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Lessons;

/// <summary>The four files of a lesson: which one is given, how, and when there is none.</summary>
public sealed class LessonFilesTests
{
    private static readonly Guid Lesson = Guid.NewGuid();
    private static readonly LessonMedia Media = new(Guid.NewGuid(), "video/quicktime", HasSd480: true, HasFhd1080: false);

    [Theory]
    [InlineData(null, VideoRendition.Hd720)]
    [InlineData("720p", VideoRendition.Hd720)]
    [InlineData("480p", VideoRendition.Sd480)]
    public async Task The_video_comes_as_a_link_to_the_version_asked_for(string? quality, VideoRendition rendition)
    {
        var storage = new FakeVideoStorage();

        var found = await new GetLessonVideo(Access(), storage).HandleAsync(new LessonVideoQuery(Lesson, quality, ThroughServer: false), default);

        Assert.Equal(new VideoDelivery(Media.VideoId, rendition, "video/quicktime", found.Value.Link, ThroughServer: false), found.Value);
        Assert.NotNull(found.Value.Link);
        Assert.Equal((Media.VideoId, rendition, TimeSpan.FromMinutes(10)), Assert.Single(storage.Links));
    }

    [Fact]
    public async Task Asked_through_the_server_no_link_is_signed()
    {
        var storage = new FakeVideoStorage();

        var found = await new GetLessonVideo(Access(), storage).HandleAsync(new LessonVideoQuery(Lesson, null, ThroughServer: true), default);

        Assert.Null(found.Value.Link);
        Assert.True(found.Value.ThroughServer);
        Assert.Empty(storage.Links);
    }

    [Theory]
    [InlineData("1080p")]
    [InlineData("4k")]
    public async Task A_version_the_video_does_not_have_is_not_made(string quality)
    {
        var found = await new GetLessonVideo(Access(), new FakeVideoStorage()).HandleAsync(new LessonVideoQuery(Lesson, quality, false), default);

        Assert.Equal(VideoErrors.FileNotMade, found.Error);
    }

    [Fact]
    public async Task The_dub_comes_as_sound_with_a_longer_link()
    {
        var storage = new FakeVideoStorage();

        var found = await Audio(storage, dubbed: true).HandleAsync(new LessonAudioQuery(Lesson, "es"), default);

        Assert.Equal((VideoRendition.DubEs, "audio/mp4"), (found.Value.Rendition, found.Value.ContentType));
        Assert.Equal((Media.VideoId, VideoRendition.DubEs, TimeSpan.FromMinutes(30)), Assert.Single(storage.Links));
    }

    [Theory]
    [InlineData("es", false)]
    [InlineData("fr", true)]
    public async Task A_language_without_a_dub_is_not_made(string language, bool dubbed)
    {
        var found = await Audio(new FakeVideoStorage(), dubbed).HandleAsync(new LessonAudioQuery(Lesson, language), default);

        Assert.Equal(VideoErrors.FileNotMade, found.Error);
    }

    [Theory]
    [InlineData("WEBVTT", true)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public async Task The_captions_are_the_ones_the_player_may_show(string? vtt, bool given)
    {
        var captions = new FakeCaptions(vtt);

        var found = await new GetLessonCaptions(Access(), captions).HandleAsync(new LessonCaptionsQuery(Lesson, "pt-BR"), default);

        Assert.Equal(given, found.IsSuccess);
        Assert.Equal((Media.VideoId, "pt-BR", false), captions.Asked);
        if (!given) Assert.Equal(VideoErrors.FileNotMade, found.Error);
    }

    [Fact]
    public async Task A_video_without_a_picture_says_so()
    {
        var picture = new LessonThumbnail([1], "image/png");

        var with = await Thumbnail(picture);
        var without = await Thumbnail(null);

        Assert.Equal(picture, with.Value);
        Assert.Equal(LessonMediaErrors.NoPicture, without.Error);
    }

    private static Task<BuildingBlocks.Domain.Result<LessonThumbnail>> Thumbnail(LessonThumbnail? picture)
    {
        var store = new FakeLessonMediaStore(Media, picture);
        return new GetLessonThumbnail(Access(store), store).HandleAsync(new LessonThumbnailQuery(Lesson), default);
    }

    private static GetLessonAudio Audio(FakeVideoStorage storage, bool dubbed) =>
        new(Access(), new DubDelivery(new DubCommands(new FakeDubs(dubbed), TimeProvider.System), storage));

    private static LessonAccess Access(FakeLessonMediaStore? store = null)
    {
        var actor = new FakeCurrentActor(PlatformRoles.Participant, Guid.NewGuid().ToString());
        return new(new FakeTenantContext(Guid.NewGuid()), actor, store ?? new FakeLessonMediaStore(Media),
            new TrainingWindow(new FakeCompanyAccess(), actor, TimeProvider.System));
    }

    private sealed class FakeCaptions(string? vtt) : IVideoCaptionReads
    {
        public (Guid, string, bool)? Asked { get; private set; }

        public Task<string?> VttAsync(Guid videoId, string language, bool includeDisabled, CancellationToken cancellationToken)
        {
            Asked = (videoId, language, includeDisabled);
            return Task.FromResult(vtt);
        }

        public Task<VideoCaptionState> StateAsync(Guid videoId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<VideoCaptionItem>> ListAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<VideoCaptionProgress> ProgressAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class FakeDubs(bool dubbed) : IDubJobs
    {
        public Task<bool> HasAudioAsync(Guid videoId, string language, CancellationToken cancellationToken) =>
            Task.FromResult(dubbed && videoId == Media.VideoId);

        public Task<VideoDub?> FindAsync(Guid videoId, string language, CancellationToken cancellationToken) => throw new NotSupportedException();

        public void Add(VideoDub dub) => throw new NotSupportedException();

        public Task SaveAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<string?> AskedVoiceAsync(Guid videoId, string language, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<string?> SubtitlesAsync(Guid videoId, string language, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<bool> HasSubtitlesAsync(Guid videoId, string language, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
