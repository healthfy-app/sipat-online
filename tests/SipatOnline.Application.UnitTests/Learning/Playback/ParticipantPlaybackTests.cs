using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Playback;
using SipatOnline.Learning.Domain.Captions;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Progress;

namespace SipatOnline.Application.UnitTests.Learning.Playback;

public sealed class ParticipantPlaybackTests
{
    private static readonly DateTimeOffset Now = new(2027, 3, 10, 15, 0, 0, TimeSpan.Zero);
    private static readonly Guid Person = Guid.NewGuid();
    private static readonly Guid Lesson = Guid.NewGuid();
    private static readonly PlayableVideo Whole = new(Guid.NewGuid(), true, "video/mp4", 60_000, HasSd480: true, HasFhd1080: true);
    private readonly SteppedClock clock = new(Now);
    private readonly FakePlaybackGrants grants = new();
    private readonly PlaybackOptions options = new() { SessionLifetime = TimeSpan.FromHours(3), StorageLinkMargin = TimeSpan.FromMinutes(5) };

    [Fact]
    public async Task A_video_opens_with_every_version_it_has_the_best_first()
    {
        var storage = new FakeVideoStorage();

        var session = (await Open(new FakePlayableVideos(Whole), storage, Whole.Id)).Value;

        Assert.Equal(["1080p", "720p", "480p"], session.Sources!.Select(source => source.Quality));
        // each one also through the API, for a network that does not reach the storage
        Assert.Equal(
            [Media("?quality=1080p&via=server"), Media("?via=server"), Media("?quality=480p&via=server")],
            session.Sources!.Select(source => source.FallbackUrl));
        // the address on its own is the version every video has
        Assert.Equal(session.Sources![1].Url, session.Url);
        Assert.Equal("video/mp4", session.ContentType);
        // the links outlive the session, so a pause near its end meets the end of the session and not a refusal of the storage
        Assert.Equal(TimeSpan.FromHours(3) + TimeSpan.FromMinutes(5), Assert.Single(storage.Links.Select(link => link.ValidFor).Distinct()));
        Assert.Equal((Now.AddHours(3), false), (session.ExpiresAt, session.IsDevelopmentDemo));
    }

    [Fact]
    public async Task A_video_with_one_version_names_none()
    {
        var video = Whole with { HasSd480 = false, HasFhd1080 = false };

        var source = Assert.Single((await Open(new FakePlayableVideos(video), new FakeVideoStorage(), video.Id)).Value.Sources!);

        Assert.Equal((null, Media("?via=server")), (source.Quality, source.FallbackUrl));
    }

    [Fact]
    public async Task A_storage_that_gives_no_links_plays_through_the_api()
    {
        var videos = new FakePlayableVideos(Whole) { Languages = new([], ["es"]) };

        var session = (await Open(videos, new FakeVideoStorage(givesLinks: false), Whole.Id)).Value;

        Assert.Equal([Media("?quality=1080p"), Media(), Media("?quality=480p")], session.Sources!.Select(source => source.Url));
        Assert.All(session.Sources!, source => Assert.Null(source.FallbackUrl));
        Assert.Null(Assert.Single(session.AudioTracks!).FallbackUrl);
        Assert.Equal(Media(), session.Url);
    }

    [Fact]
    public async Task The_languages_come_with_portuguese_first_and_libras_apart()
    {
        var videos = new FakePlayableVideos(Whole)
        {
            // there is no dubbed file in French
            Languages = new(["es", CaptionLanguages.SignLanguage, "en", CaptionLanguages.Portuguese], ["es", "fr"]),
        };

        var session = (await Open(videos, new FakeVideoStorage(), Whole.Id)).Value;

        Assert.Equal([("pt-BR", "Português"), ("en", "English"), ("es", "Español")], session.Captions!.Select(caption => (caption.Language, caption.Label)));
        Assert.Equal($"/api/learning/lessons/{Lesson:D}/captions/pt-BR", session.Captions![0].Url);
        Assert.Equal($"/api/learning/lessons/{Lesson:D}/captions/libras", session.SignLanguageUrl);
        Assert.Equal(new PlaybackAudioTrack($"/api/learning/lessons/{Lesson:D}/audio/es", "es", "Español", $"/api/learning/lessons/{Lesson:D}/audio/es?via=server"), Assert.Single(session.AudioTracks!));
    }

    [Fact]
    public async Task A_video_without_libras_offers_none() =>
        Assert.Null((await Open(new FakePlayableVideos(Whole), new FakeVideoStorage(), Whole.Id)).Value.SignLanguageUrl);

    [Fact]
    public async Task A_video_that_is_not_there_or_not_ready_opens_no_session()
    {
        var converting = Whole with { IsReady = false };
        var playback = Playback(new FakePlayableVideos(converting), new FakeVideoStorage());

        Assert.Equal(PlaybackErrors.NotReady, await Refused(playback, Reference(converting.Id)));
        Assert.Equal(PlaybackErrors.Unavailable, await Refused(playback, Reference(Guid.NewGuid())));
        Assert.Equal(PlaybackErrors.Unavailable, await Refused(playback, "demo:abertura"));
        Assert.Equal(PlaybackErrors.Unavailable, await Refused(playback, "youtube:abc123"));
        Assert.Equal(PlaybackErrors.Unavailable, (await playback.CreateSessionAsync(Reference(converting.Id), Guid.Empty, Lesson, CancellationToken.None)).Error);
        Assert.Equal(PlaybackErrors.Unavailable, (await playback.CreateSessionAsync(Reference(converting.Id), Person, Guid.Empty, CancellationToken.None)).Error);
        Assert.Empty(grants.Opened);
    }

    [Fact]
    public async Task A_video_of_another_place_opens_only_the_session()
    {
        var videos = new FakePlayableVideos { External = { [(VideoProvider.YouTube, "abc123")] = Whole, [(VideoProvider.Vimeo, "9")] = Whole with { DurationMilliseconds = 0 } } };
        var playback = Playback(videos, new FakeVideoStorage());

        var session = (await playback.CreateSessionAsync("youtube:abc123", Person, Lesson, CancellationToken.None)).Value;

        Assert.Equal((string.Empty, null, Now.AddHours(3)), (session.Url, session.ContentType, session.ExpiresAt));
        Assert.Empty(session.Sources!);
        var grant = Assert.Single(grants.Opened);
        Assert.Equal((session.SessionId, Person, Lesson, Whole.Id, 60_000L), (grant.Id, grant.ParticipantId, grant.LessonId, grant.VideoId, grant.DurationMilliseconds));
        // without its length there is nothing to check what is watched against
        Assert.Equal(PlaybackErrors.Unavailable, await Refused(playback, "vimeo:9"));
    }

    [Fact]
    public async Task Only_what_fits_the_session_is_accepted_and_kept()
    {
        var playback = Playback(new FakePlayableVideos(Whole), new FakeVideoStorage());
        var session = (await playback.CreateSessionAsync(Reference(Whole.Id), Person, Lesson, CancellationToken.None)).Value;
        clock.Now = Now.AddSeconds(30);

        Assert.True(await playback.VerifyRangeAsync(session.SessionId, Person, Lesson, 0, 30_000, CancellationToken.None));
        Assert.False(await playback.VerifyRangeAsync(session.SessionId, Guid.NewGuid(), Lesson, 30_000, 31_000, CancellationToken.None));
        Assert.False(await playback.VerifyRangeAsync(Guid.NewGuid(), Person, Lesson, 30_000, 31_000, CancellationToken.None));

        Assert.Equal([new WatchedRange(0, 30_000)], Assert.Single(grants.Saved).WatchedRanges);
    }

    private static string Media(string asked = "") => $"/api/learning/lessons/{Lesson:D}/media{asked}";

    private static string Reference(Guid videoId) => LessonReference.For(videoId, VideoProvider.Sipat, null);

    private static async Task<DomainError> Refused(ParticipantPlayback playback, string reference) =>
        (await playback.CreateSessionAsync(reference, Person, Lesson, CancellationToken.None)).Error;

    private Task<Result<PlaybackSession>> Open(FakePlayableVideos videos, FakeVideoStorage storage, Guid videoId) =>
        Playback(videos, storage).CreateSessionAsync(Reference(videoId), Person, Lesson, CancellationToken.None);

    private ParticipantPlayback Playback(FakePlayableVideos videos, FakeVideoStorage storage) =>
        new(new CatalogMedia(videos, new PlaybackSources(storage, options)), grants, options, clock);
}
