using SipatOnline.Learning.Application.Captions.Work;
using SipatOnline.Learning.Domain.Captions;
using SipatOnline.Learning.Domain.Dubs;

namespace SipatOnline.Application.UnitTests.Learning.Captions;

/// <summary>What the queue of the subtitles and the dubs makes next, how long it rests, and what it does when it is told "not now".</summary>
public sealed class CaptionQueueTests
{
    private const string Portuguese = CaptionLanguages.Portuguese;

    private readonly Guid video = Guid.NewGuid();
    private readonly CaptionScene scene = new();

    [Fact]
    public async Task The_front_goes_before_everything_and_the_dubs_after_everything()
    {
        var (front, translation, asked, newest) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        scene.Captions.Front = new FrontJob(new CaptionJob(front, Portuguese), CaptionScene.Now);
        scene.Captions.Translation = new CaptionJob(translation, "es");
        scene.Captions.Asked = asked;
        scene.Captions.Uncaptioned = newest;
        scene.Dubs.Waiting = new CaptionJob(video, "es");

        Assert.Equal(Subtitles(front, Portuguese), await scene.Head.NextAsync(default));
        scene.Captions.Front = null;
        Assert.Equal(Subtitles(translation, "es"), await scene.Head.NextAsync(default));
        scene.Captions.Translation = null;
        Assert.Equal(Subtitles(asked, Portuguese), await scene.Head.NextAsync(default));
        scene.Captions.Asked = null;
        Assert.Equal(Subtitles(newest, Portuguese), await scene.Head.NextAsync(default));
        scene.Captions.Uncaptioned = null;
        Assert.Equal(Dub(video), await scene.Head.NextAsync(default));
        scene.Dubs.Waiting = null;
        Assert.Null(await scene.Head.NextAsync(default));

        // a try that failed waits an hour for the next one, and there are three of them
        Assert.Equal((CaptionScene.Now.AddHours(-1), 3), scene.Captions.Retry);
        Assert.Equal((CaptionScene.Now.AddHours(-1), 3), scene.Dubs.Retry);
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    [InlineData(1, false)]
    public async Task Of_a_dub_and_subtitles_at_the_front_the_one_put_there_first_goes(int minutes, bool dubFirst)
    {
        scene.Captions.Front = new FrontJob(new CaptionJob(video, "es"), CaptionScene.Now);
        scene.Dubs.Front = new FrontJob(new CaptionJob(video, "es"), CaptionScene.Now.AddMinutes(minutes));

        Assert.Equal(dubFirst ? Dub(video) : Subtitles(video, "es"), await scene.Head.NextAsync(default));
        // alone there, the dub goes before the subtitles that only wait
        (scene.Captions.Front, scene.Captions.Asked) = (null, Guid.NewGuid());
        Assert.Equal(Dub(video), await scene.Head.NextAsync(default));
    }

    [Fact]
    public async Task Paused_nothing_goes_not_even_the_front()
    {
        scene.Captions.Front = new FrontJob(new CaptionJob(video, Portuguese), CaptionScene.Now);
        scene.Dubs.Front = new FrontJob(new CaptionJob(video, "es"), CaptionScene.Now);
        scene.Dubs.Waiting = new CaptionJob(video, "es");
        await scene.Captions.SetPausedAsync(true, CaptionScene.Now, default);

        Assert.Null(await scene.Head.NextAsync(default));
    }

    [Fact]
    public async Task With_automatic_subtitles_off_only_what_someone_asked_for_goes()
    {
        var manual = new CaptionScene { Settings = scene.Settings with { AutoCaption = false } };
        manual.Captions.Uncaptioned = Guid.NewGuid();
        Assert.Null(await manual.Head.NextAsync(default));

        manual.Dubs.Waiting = new CaptionJob(video, "es");
        Assert.Equal(Dub(video), await manual.Head.NextAsync(default));
    }

    [Fact]
    public async Task Each_turn_makes_one_thing_and_rests_as_long_as_it_asks_for()
    {
        scene.Captions.Keep(video, Portuguese, vtt: "WEBVTT\n\n00:00:01.000 --> 00:00:02.000\nBom dia.");
        scene.Dubs.Add(new VideoDub(video, "es"));
        scene.Dubs.Subtitles[(video, "es")] = "WEBVTT\n\n00:00:01.000 --> 00:00:02.000\nBuen día.";
        scene.Captions.Translation = new CaptionJob(video, "es");
        scene.Captions.Asked = video;
        scene.Dubs.Waiting = new CaptionJob(video, "es");

        Assert.Equal(CaptionScene.Pace.BetweenTranslations, await scene.Turn.RunAsync(default));
        scene.Captions.Translation = null;
        Assert.Equal(CaptionScene.Pace.BetweenVideos, await scene.Turn.RunAsync(default));
        scene.Captions.Asked = null;
        Assert.Equal(CaptionScene.Pace.BetweenVideos, await scene.Turn.RunAsync(default));
        scene.Dubs.Waiting = null;
        Assert.Equal(CaptionScene.Pace.Idle, await scene.Turn.RunAsync(default));

        Assert.Equal(["translated es", "captioned", "dubbed es"], scene.Log.Lines);
    }

    [Fact]
    public async Task Told_not_now_the_queue_waits_until_when_it_was_said_without_spending_an_attempt()
    {
        var caption = scene.Captions.Keep(video, Portuguese, CaptionStatus.Queued, vtt: null);
        scene.Captions.Asked = video;
        scene.Engines.Wrong = new EngineBusyException("4006", CaptionScene.Now.AddHours(3), daily: true);

        Assert.Equal(TimeSpan.FromHours(3), await scene.Turn.RunAsync(default));
        Assert.Equal(new QueueHold(CaptionScene.Now.AddHours(3), Daily: true), scene.Activity.Held);
        Assert.Equal((CaptionStatus.Queued, 0), (caption.Status, caption.Attempts));
        Assert.Equal(["held"], scene.Log.Lines);

        // the wait is over: it goes on by itself, and the panel no longer says it waits
        scene.Engines.Wrong = null;
        await scene.Turn.RunAsync(default);
        Assert.Equal(CaptionStatus.Ready, caption.Status);
        Assert.Null(scene.Activity.Held);
    }

    [Fact]
    public async Task Told_not_now_until_a_time_already_past_the_queue_rests_as_if_it_were_empty()
    {
        scene.Captions.Asked = video;
        scene.Engines.Wrong = new EngineBusyException("429", CaptionScene.Now, daily: false);

        Assert.Equal(CaptionScene.Pace.Idle, await scene.Turn.RunAsync(default));
        Assert.Equal(new QueueHold(CaptionScene.Now + CaptionScene.Pace.Idle, Daily: false), scene.Activity.Held);
    }

    [Fact]
    public async Task A_try_shows_in_the_panel_while_it_lasts_and_what_goes_wrong_is_kept()
    {
        var wrong = new IOException();
        QueueRun? shown = null;
        Exception? kept = null;

        await TryAsync(() => { shown = scene.Activity.Current; throw wrong; }, exception => kept = exception, default);

        Assert.Equal(new QueueRun(video, CaptionScene.Now, "es"), shown);
        Assert.Same(wrong, kept);
        Assert.Null(scene.Activity.Current);
    }

    [Fact]
    public async Task Not_now_and_an_api_stopping_are_not_a_failure_but_a_request_out_of_time_is()
    {
        using var stopping = new CancellationTokenSource();
        await stopping.CancelAsync();
        var kept = new List<Exception>();

        await Assert.ThrowsAsync<EngineBusyException>(
            () => TryAsync(() => throw new EngineBusyException("429", CaptionScene.Now, daily: false), kept.Add, default));
        await Assert.ThrowsAsync<OperationCanceledException>(() => TryAsync(() => throw new OperationCanceledException(), kept.Add, stopping.Token));
        Assert.Empty(kept);
        Assert.Null(scene.Activity.Current);

        await TryAsync(() => throw new TaskCanceledException(), kept.Add, default);
        Assert.Single(kept);
    }

    private Task TryAsync(Action make, Action<Exception> failed, CancellationToken cancellationToken) =>
        scene.Tries.RunAsync(
            video, "es", () => { make(); return Task.CompletedTask; }, exception => { failed(exception); return Task.CompletedTask; }, cancellationToken);

    private static QueuedWork Subtitles(Guid of, string language) => new(new CaptionJob(of, language), IsDub: false);

    private static QueuedWork Dub(Guid of) => new(new CaptionJob(of, "es"), IsDub: true);
}
