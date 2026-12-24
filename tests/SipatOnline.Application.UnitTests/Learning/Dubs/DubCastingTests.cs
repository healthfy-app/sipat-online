using SipatOnline.Application.UnitTests.Learning.Captions;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Captions.Work;
using SipatOnline.Learning.Domain.Dubs;

namespace SipatOnline.Application.UnitTests.Learning.Dubs;

/// <summary>A dub with a voice for each person who speaks in the video.</summary>
public sealed class DubCastingTests
{
    private const string TwoPeople =
        "WEBVTT\n\n00:00:01.000 --> 00:00:04.000\nHoy hacemos un jugo verde.\n\n00:00:05.000 --> 00:00:09.000\n¿Con manzana?\n\n";

    private readonly Guid video = Guid.NewGuid();
    private readonly CaptionScene scene = new();

    [Fact]
    public async Task Each_person_speaks_in_a_voice_of_their_own_and_the_video_is_heard_only_once()
    {
        var dub = Asked(DubVoices.Each);
        scene.People.Heard = new HeardPeople(
            [new SpeakingTurn(1, 4, 0), new SpeakingTurn(5, 9, 1)], new Dictionary<int, double> { [0] = 205, [1] = 230 });

        await scene.Dubbing.MakeAsync(new CaptionJob(video, "es"), default);
        dub.Request(DubVoices.Each, CaptionScene.Now.AddMinutes(1));
        await scene.Dubbing.MakeAsync(new CaptionJob(video, "es"), default);

        Assert.Equal(["speaker-female-2", "speaker-female"], scene.Studio.Spoken.Take(2).Select(line => line.Speaker));
        Assert.Equal((DubStatus.Ready, "speaker-female-2, speaker-female"), (dub.Status, dub.Speaker));
        Assert.Equal(1, scene.People.Listened);
        Assert.Equal(["2 people heard", "dubbed es", "dubbed es"], scene.Log.Lines);
    }

    [Theory]
    [InlineData(DubVoices.Female)]
    [InlineData(DubVoices.Male)]
    public async Task Asked_for_in_one_voice_nobody_pays_to_hear_the_video(string voice)
    {
        var dub = Asked(voice);

        await scene.Dubbing.MakeAsync(new CaptionJob(video, "es"), default);

        Assert.Equal(($"speaker-{voice}", 0), (dub.Speaker, scene.People.Listened));
    }

    [Fact]
    public async Task When_the_people_cannot_be_told_apart_the_dub_comes_in_one_voice_and_the_next_one_listens_again()
    {
        var dub = Asked(DubVoices.Each);
        scene.People.Wrong = new WorkFailedException("nobody");

        await scene.Dubbing.MakeAsync(new CaptionJob(video, "es"), default);

        Assert.Equal((DubStatus.Ready, "speaker-female"), (dub.Status, dub.Speaker));
        Assert.Equal(["people not told", "dubbed es"], scene.Log.Lines);
        Assert.Empty(scene.Casts.Kept);
    }

    [Fact]
    public async Task With_no_more_minutes_for_the_day_the_dub_waits_as_it_was()
    {
        var dub = Asked(DubVoices.Each);
        scene.People.Wrong = new EngineBusyException("429", CaptionScene.Now.AddHours(3), daily: true);

        await Assert.ThrowsAsync<EngineBusyException>(() => scene.Dubbing.MakeAsync(new CaptionJob(video, "es"), default));

        Assert.Equal((DubStatus.Queued, 0, false), (dub.Status, dub.Attempts, dub.HasAudio));
    }

    [Fact]
    public async Task Asked_for_again_while_it_was_made_it_goes_on_waiting_and_what_was_made_plays()
    {
        var dub = Asked(DubVoices.Each);
        scene.Studio.Meanwhile = () => dub.Request(DubVoices.Male, CaptionScene.Now.AddMinutes(1));

        await scene.Dubbing.MakeAsync(new CaptionJob(video, "es"), default);

        Assert.Equal((DubStatus.Queued, DubVoices.Male, "speaker-female"), (dub.Status, dub.Voice, dub.Speaker));
    }

    private VideoDub Asked(string voice)
    {
        var dub = new VideoDub(video, "es");
        dub.Request(voice, CaptionScene.Now);
        scene.Dubs.Add(dub);
        scene.Dubs.Subtitles[(video, "es")] = TwoPeople;
        return dub;
    }
}
