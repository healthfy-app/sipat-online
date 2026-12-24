using SipatOnline.Application.UnitTests.Learning.Fakes.Captions;
using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.Application.UnitTests.Learning.Videos;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Learning.Application.Captions;
using SipatOnline.Learning.Application.Captions.Work;
using SipatOnline.Learning.Application.Dubs;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Dubs;

namespace SipatOnline.Application.UnitTests.Learning.Dubs;

/// <summary>The dub of a video: asked for, put at the front and listened to.</summary>
public sealed class DubUseCaseTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);

    private readonly Guid video = Guid.NewGuid();
    private readonly FixedClock clock = new(Now);
    private readonly VideoScene scene = new();

    private CaptionChanges Changes => new(scene.Access, scene.Changes, new FakeCaptions().States);

    [Fact]
    public async Task A_dub_is_asked_for_in_the_voice_said_and_again_with_every_try_back()
    {
        var dubs = new FakeDubs(scene.Journal) { WithSubtitles = [video] };
        var request = new RequestDub(dubs, Changes, clock);

        Assert.True((await request.HandleAsync(new RequestDubCommand(video, "es", "male"), default)).IsSuccess);
        Assert.Equal(["begin", "dubs:save", "audit:learning.video_dub.requested", "commit"], scene.Journal);
        var line = Assert.Single(scene.Audit.Records);
        Assert.Equal(("platform_course_video", video.ToString("D"), "es"), (line.SubjectType, line.SubjectId, line.Detail));
        var dub = Assert.Single(dubs.Kept).Value;
        dub.Record(DubOutcome.Failed("out"), new AskedDub(DubVoices.Male, Now), Now);
        Assert.True((await request.HandleAsync(new RequestDubCommand(video, "es", null), default)).IsSuccess);

        Assert.Same(dub, Assert.Single(dubs.Kept).Value);
        Assert.Equal((DubStatus.Queued, 0, DubVoices.Each), (dub.Status, dub.Attempts, dub.Voice));
    }

    [Fact]
    public async Task Without_subtitles_in_that_language_there_is_nothing_to_speak()
    {
        var request = new RequestDub(new FakeDubs(scene.Journal) { WithSubtitles = [video] }, Changes, clock);

        Assert.Equal(DubErrors.NothingToSpeak, (await request.HandleAsync(new RequestDubCommand(Guid.NewGuid(), "es", null), default)).Error);
        Assert.Equal(DubErrors.NothingToSpeak, (await request.HandleAsync(new RequestDubCommand(video, "en", null), default)).Error);
        // nothing is saved, and nothing is said in the history
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task A_dub_that_waits_goes_to_the_front()
    {
        var dubs = new FakeDubs(scene.Journal);
        dubs.Add(new VideoDub(video, "es"));

        var put = await new PutInQueueFront(new FakeCaptions(), dubs, Changes, clock)
            .HandleAsync(new PutInQueueFrontCommand(video, "es", Dub: true), default);

        Assert.True(put.IsSuccess);
        Assert.Equal(Now, dubs.Kept[(video, "es")].PrioritizedAt);
        Assert.Equal(["begin", "dubs:save", "audit:learning.video_dub.put_in_front", "commit"], scene.Journal);
    }

    [Fact]
    public async Task The_operation_listens_to_it_with_the_link_of_a_preview()
    {
        var storage = new FakeVideoStorage();
        var get = new GetDub(new DubDelivery(new FakeDubs { WithSound = [video] }, new VideoHandover(storage)), new VideoLinkOptions());

        var sound = await get.HandleAsync(new GetDubQuery(video, "es", ThroughServer: false), default);

        Assert.Equal((VideoRendition.DubEs, "audio/mp4"), (sound.Value.Rendition, sound.Value.ContentType));
        Assert.Equal((video, VideoRendition.DubEs, TimeSpan.FromMinutes(10)), Assert.Single(storage.Links));
        Assert.Equal(VideoErrors.FileNotMade, (await get.HandleAsync(new GetDubQuery(Guid.NewGuid(), "es", ThroughServer: false), default)).Error);
    }
}
