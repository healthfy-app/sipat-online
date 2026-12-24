using SipatOnline.Learning.Application.Captions;
using SipatOnline.Learning.Application.Captions.Work;
using SipatOnline.Learning.Domain.Captions;
using SipatOnline.Learning.Domain.Dubs;

namespace SipatOnline.Application.UnitTests.Learning.Captions;

/// <summary>What the panels of the operation say of the subtitles: of one video, of each one in the library, and how far it all is.</summary>
public sealed class CaptionPanelTests
{
    private const string Portuguese = CaptionLanguages.Portuguese;

    private readonly Guid video = Guid.NewGuid();
    private readonly CaptionScene scene = new();

    [Theory]
    [InlineData(null, "Ready", "Queued", "Failed")]
    [InlineData(Portuguese, "Running", "Queued", "Failed")]
    [InlineData("es", "Ready", "Running", "Failed")]
    [InlineData("dub:es", "Ready", "Queued", "Running")]
    public async Task Only_what_the_queue_is_making_shows_as_being_made(string? doing, string portuguese, string spanish, string dub)
    {
        scene.Captions.Keep(video, Portuguese);
        scene.Captions.Keep(video, "es", CaptionStatus.Queued, vtt: null);
        scene.Captions.Dubs[video] = new DubRow("es", DubStatus.Failed, "Não há voz", Speaker: "speaker-a", Voice: null);
        if (doing is not null) Make(video, doing);

        var state = await scene.States.OfAsync(video, default);

        var translation = Assert.Single(state.Translations);
        var sound = Assert.Single(state.Dubs);
        Assert.Equal((portuguese, spanish, dub), (state.Status, translation.Status, sound.Status));
        Assert.Equal((true, "Español", false), (state.HasCaptions, translation.Label, translation.HasCaptions));
        // the old sound still plays, and the voice nobody chose is the woman's
        Assert.Equal((true, "Não há voz", DubVoices.Female), (sound.HasAudio, sound.Error, sound.Voice));
    }

    [Theory]
    [InlineData(DubVoices.Each, 1)]
    [InlineData(DubVoices.Male, 0)]
    [InlineData(null, 0)]
    public async Task The_people_of_a_video_show_only_when_each_one_has_a_voice(string? voice, int shown)
    {
        scene.Captions.Dubs[video] = new DubRow("es", DubStatus.Ready, Error: null, Speaker: "speaker-a", voice);
        scene.Casts.Kept[video] = VideoCast.Of(video, new HeardPeople([new SpeakingTurn(3, 9, 0)], new Dictionary<int, double> { [0] = 110 }));

        var people = Assert.Single((await scene.States.OfAsync(video, default)).Dubs).People;

        Assert.Equal(Enumerable.Repeat(new VideoDubPerson(1, DubVoices.Male, 3), shown), people);
    }

    [Fact]
    public async Task A_video_with_nothing_yet_says_so_whatever_is_being_made_of_another()
    {
        Make(Guid.NewGuid(), Portuguese);

        var state = await scene.States.OfAsync(video, default);

        Assert.Equal((ShownStatus.None, false, true), (state.Status, state.HasCaptions, state.Configured));
        Assert.Empty(state.Translations);
        Assert.Empty(state.Dubs);
    }

    [Fact]
    public async Task The_library_goes_by_title_and_says_where_each_video_stands()
    {
        var (water, height, boots) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        foreach (var (id, title) in new[] { (boots, "Botas"), (water, "Água"), (height, "Altura") })
        {
            scene.Captions.Ready.Add(id);
            scene.Captions.Titles[id] = title;
        }

        scene.Captions.Keep(boots, Portuguese).Record(CaptionOutcome.Failed("Sem áudio"), since: default, CaptionScene.Now);
        scene.Captions.Keep(height, Portuguese, CaptionStatus.Queued, vtt: null);
        Make(height, Portuguese);

        var library = await scene.States.LibraryAsync(default);

        Assert.Equal([("Água", ShownStatus.None), ("Altura", ShownStatus.Running), ("Botas", CaptionStatus.Failed)], library.Select(item => (item.Title, item.Status)));
        Assert.Equal((boots, "Sem áudio", 1, CaptionScene.Now), (library[2].VideoId, library[2].Error, library[2].Attempts, library[2].UpdatedAt));
    }

    [Theory]
    [InlineData(Portuguese, "Running")]
    [InlineData("es", "Ready")]
    [InlineData("dub:es", "Ready")]
    public async Task In_the_library_only_the_subtitles_being_made_show_as_being_made(string doing, string shown)
    {
        scene.Captions.Titles[video] = "Botas";
        scene.Captions.Keep(video, Portuguese);
        Make(video, doing);

        Assert.Equal(shown, Assert.Single(await scene.States.LibraryAsync(default)).Status);
    }

    [Fact]
    public async Task The_progress_counts_what_is_made_and_what_still_waits_for_the_queue()
    {
        // turned off they were made all the same; a video with no line in the table waits too
        foreach (var status in new[] { CaptionStatus.Ready, CaptionStatus.Ready, CaptionStatus.Disabled, CaptionStatus.Empty, CaptionStatus.Failed, CaptionStatus.Queued })
        {
            scene.Captions.Keep(Guid.NewGuid(), Portuguese, status);
        }

        scene.Captions.Ready.Add(video);
        scene.Captions.Keep(video, "es", CaptionStatus.Queued);
        scene.Captions.Keep(video, "en", CaptionStatus.Failed);

        var progress = await scene.Progress.ReadAsync(default);

        Assert.Equal((7, 3, 1, 1), (progress.Total, progress.Captioned, progress.WithoutSpeech, progress.Failed));
        Assert.Equal((2, 1), (progress.Waiting, progress.Asked));
        // every language there is something in, and the ones the queue translates to by itself
        Assert.Equal([new("en", "English", 0, 0, 1), new("es", "Español", 0, 1, 0), new("libras", "Libras", 0, 0, 0)], progress.Translations);
        Assert.Equal((null, null, null), (progress.CurrentVideoId, progress.CurrentTitle, progress.HeldUntil));
    }

    [Fact]
    public async Task Subtitles_of_a_video_that_is_no_longer_ready_do_not_make_the_wait_negative()
    {
        scene.Captions.Keep(video, Portuguese);
        scene.Captions.Ready.Clear();

        Assert.Equal(0, (await scene.Progress.ReadAsync(default)).Waiting);
    }

    [Theory]
    [InlineData(Portuguese, null)]
    [InlineData("es", "es")]
    [InlineData("dub:es", "dub:es")]
    public async Task The_progress_says_what_is_being_made_since_when_and_in_what_language(string doing, string? language)
    {
        scene.Captions.Titles[video] = "Altura";
        Make(video, doing);

        var progress = await scene.Progress.ReadAsync(default);

        Assert.Equal(
            (video, "Altura", CaptionScene.Now, language),
            (progress.CurrentVideoId, progress.CurrentTitle, progress.CurrentSince, progress.CurrentLanguage));
    }

    [Fact]
    public async Task The_wait_for_the_engine_shows_only_until_it_is_over()
    {
        var until = CaptionScene.Now.AddMinutes(5);
        scene.Activity.Hold(new QueueHold(until, Daily: true));
        var waiting = await scene.Progress.ReadAsync(default);

        scene.Clock.Now = until;
        var over = await scene.Progress.ReadAsync(default);

        Assert.Equal((until, true), (waiting.HeldUntil, waiting.HeldDaily));
        Assert.Equal((null, false), (over.HeldUntil, over.HeldDaily));
    }

    private void Make(Guid of, string doing) => scene.Activity.Start(new QueueRun(of, CaptionScene.Now, doing));
}
