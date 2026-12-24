using System.Text;
using SipatOnline.Application.UnitTests.Learning.Fakes.Captions;
using SipatOnline.Application.UnitTests.Learning.Videos;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Captions;
using SipatOnline.Learning.Application.Captions.Translations;
using SipatOnline.Learning.Application.Captions.Work;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Captions;

namespace SipatOnline.Application.UnitTests.Learning.Captions;

/// <summary>What the operation does with the subtitles of a video, and with the queue.</summary>
public sealed class CaptionUseCaseTests
{
    private const string Cue = "00:00.000 --> 00:02.000\nOlá";
    private const string Written = "WEBVTT\n\n00:00:00.000 --> 00:00:02.000\nOlá\n\n";

    private static readonly DateTimeOffset Now = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);
    private static readonly CaptionQueueSettings Settings = new(true, TimeSpan.FromHours(1), 3, true, ["es", CaptionLanguages.SignLanguage]);

    private readonly FixedClock clock = new(Now);
    private readonly Guid video = Guid.NewGuid();
    private readonly VideoScene scene = new();
    private readonly FakeCaptions captions;

    public CaptionUseCaseTests() => captions = new FakeCaptions(scene.Journal);

    private CaptionChanges Changes => new(scene.Access, scene.Changes, captions.States);

    [Fact]
    public async Task Subtitles_are_asked_for_again_with_every_try_back_and_only_for_a_ready_video()
    {
        captions.Keep(video, CaptionLanguages.Portuguese, CaptionStatus.Failed, attempts: 3);
        var request = new RequestCaptions(captions, Changes, clock);

        var state = await request.HandleAsync(new RequestCaptionsCommand(video), default);

        Assert.Equal(CaptionStatus.Queued, state.Value.Status);
        Assert.Equal(0, (await captions.FindAsync(video, CaptionLanguages.Portuguese, default))!.Attempts);
        Assert.Equal(CaptionErrors.VideoNotReady, (await request.HandleAsync(new RequestCaptionsCommand(Guid.NewGuid()), default)).Error);
        // the refusal saved nothing and is not in the history
        Assert.Equal(["begin", "captions:save", "audit:learning.video_captions.requested", "commit"], scene.Journal);
        var line = Assert.Single(scene.Audit.Records);
        Assert.Equal(("platform_course_video", video.ToString("D"), CaptionLanguages.Portuguese), (line.SubjectType, line.SubjectId, line.Detail));
    }

    [Fact]
    public async Task The_operation_reads_even_the_subtitles_turned_off()
    {
        captions.Keep(video, "es", CaptionStatus.Disabled);
        var get = new GetCaptionFile(captions);

        Assert.Equal("WEBVTT", (await get.HandleAsync(new CaptionFileQuery(video, "es"), default)).Value.Vtt);
        Assert.True(captions.AskedFile!.Value.IncludeDisabled);
        Assert.Equal(VideoErrors.FileNotMade, (await get.HandleAsync(new CaptionFileQuery(video, "en"), default)).Error);
    }

    [Fact]
    public async Task Turned_off_the_file_stays_and_there_has_to_be_one()
    {
        var waiting = Guid.NewGuid();
        captions.Keep(video, CaptionLanguages.Portuguese);
        captions.Keep(waiting, CaptionLanguages.Portuguese, CaptionStatus.Queued, vtt: null);
        var disable = new DisableCaptions(captions, Changes, clock);

        Assert.Equal(CaptionStatus.Disabled, (await disable.HandleAsync(new DisableCaptionsCommand(video, true), default)).Value.Status);
        Assert.Equal(["begin", "captions:save", "audit:learning.video_captions.turned_off", "commit"], scene.Journal);
        Assert.Equal(CaptionStatus.Ready, (await disable.HandleAsync(new DisableCaptionsCommand(video, false), default)).Value.Status);
        Assert.Equal(CaptionErrors.NotMade, (await disable.HandleAsync(new DisableCaptionsCommand(waiting, true), default)).Error);
        Assert.Equal(["learning.video_captions.turned_off", "learning.video_captions.turned_on"], scene.Audit.Records.Select(line => line.Action));
        Assert.All(scene.Audit.Records, line => Assert.Equal((video.ToString("D"), CaptionLanguages.Portuguese), (line.SubjectId, line.Detail)));
    }

    [Fact]
    public async Task A_translation_needs_ready_portuguese_and_a_language_there_is()
    {
        captions.Keep(video, CaptionLanguages.Portuguese);
        captions.Keep(video, "en", CaptionStatus.Disabled);
        var translate = new TranslateCaptions(captions, captions.States, Changes, clock);

        Assert.True((await translate.HandleAsync(new TranslateCaptionsCommand(video, "es"), default)).IsSuccess);
        Assert.Equal(CaptionStatus.Queued, (await captions.FindAsync(video, "es", default))!.Status);
        Assert.Equal(CaptionErrors.NothingToTranslate, (await translate.HandleAsync(new TranslateCaptionsCommand(video, "fr"), default)).Error);
        Assert.Equal(CaptionErrors.NothingToTranslate, (await translate.HandleAsync(new TranslateCaptionsCommand(Guid.NewGuid(), "es"), default)).Error);

        // turned off it stays off, and the history does not say it was asked for
        Assert.True((await translate.HandleAsync(new TranslateCaptionsCommand(video, "en"), default)).IsSuccess);
        Assert.Equal(CaptionStatus.Disabled, (await captions.FindAsync(video, "en", default))!.Status);
        Assert.Equal(["begin", "captions:save", "audit:learning.video_captions.translation_requested", "commit"], scene.Journal);
        Assert.Equal("es", Assert.Single(scene.Audit.Records).Detail);
    }

    [Fact]
    public async Task Corrected_portuguese_sends_every_language_to_be_made_again_but_the_ones_corrected_by_hand()
    {
        captions.Keep(video, CaptionLanguages.Portuguese);
        captions.Keep(video, "es", revised: true);

        var state = await UploadAsync(CaptionLanguages.Portuguese, Cue);

        Assert.True(state.IsSuccess);
        var portuguese = (await captions.FindAsync(video, CaptionLanguages.Portuguese, default))!;
        Assert.Equal((Written, true, VideoCaption.ManualEngine), (portuguese.Vtt, portuguese.Revised, portuguese.Engine));
        Assert.Equal(CaptionStatus.Ready, (await captions.FindAsync(video, "es", default))!.Status);
        Assert.Equal(CaptionStatus.Queued, (await captions.FindAsync(video, CaptionLanguages.SignLanguage, default))!.Status);
        // the languages sent back go in the same save, and the line is of the file that was written
        Assert.Equal(["begin", "captions:save", "audit:learning.video_captions.written", "commit"], scene.Journal);
        var line = Assert.Single(scene.Audit.Records);
        Assert.Equal((video.ToString("D"), CaptionLanguages.Portuguese), (line.SubjectId, line.Detail));
    }

    [Fact]
    public async Task A_file_without_a_line_in_an_unknown_language_or_of_a_video_out_of_the_library_is_refused()
    {
        captions.Keep(video, CaptionLanguages.Portuguese);

        Assert.Equal(CaptionErrors.FileInvalid, (await UploadAsync("es", "nada")).Error);
        Assert.Equal(CaptionErrors.LanguageUnknown, (await UploadAsync("fr", Cue)).Error);
        // the file is fine: it is the video that is not ours
        Assert.Equal(CaptionErrors.VideoNotReady, (await UploadAsync("es", Cue, Guid.NewGuid())).Error);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task Every_video_without_a_translation_goes_to_the_queue_at_once()
    {
        captions.Keep(video, CaptionLanguages.Portuguese);
        captions.Keep(Guid.NewGuid(), CaptionLanguages.Portuguese);
        captions.Keep(Guid.NewGuid(), CaptionLanguages.Portuguese, CaptionStatus.Queued);
        var translate = new TranslateMissingCaptions(new MissingTranslations(captions, captions, clock), captions.Progress, scene.Access, scene.Changes);

        Assert.Equal(2, (await translate.HandleAsync(new TranslateMissingCaptionsCommand("es"), default)).Value.Asked);
        Assert.Equal(["begin", "captions:save", "audit:learning.video_captions.missing_requested", "commit"], scene.Journal);
        Assert.Equal(0, (await translate.HandleAsync(new TranslateMissingCaptionsCommand("es"), default)).Value.Asked);
        Assert.Equal(0, (await translate.HandleAsync(new TranslateMissingCaptionsCommand("fr"), default)).Value.Asked);
        // the whole library is read at once, not a query per video
        Assert.Equal(1, captions.BulkReads);
        // only what went to the queue is in the history
        Assert.Equal("es · 2 vídeos", Assert.Single(scene.Audit.Records).Detail);
    }

    [Fact]
    public async Task Libras_catches_up_with_the_library_and_leaves_what_a_person_corrected()
    {
        captions.Keep(video, CaptionLanguages.Portuguese);
        var again = Guid.NewGuid();
        captions.Keep(again, CaptionLanguages.Portuguese);
        captions.Keep(again, CaptionLanguages.SignLanguage);
        var corrected = Guid.NewGuid();
        captions.Keep(corrected, CaptionLanguages.Portuguese);
        captions.Keep(corrected, CaptionLanguages.SignLanguage, revised: true);
        captions.WordByWord.AddRange([again, corrected]);

        await new SignLanguageCatchUp(captions, captions, new MissingTranslations(captions, captions, clock), Settings, clock).QueueAsync(default);

        async Task<string> StatusOf(Guid of) => (await captions.FindAsync(of, CaptionLanguages.SignLanguage, default))!.Status;
        Assert.Equal((CaptionStatus.Queued, CaptionStatus.Queued, CaptionStatus.Ready), (await StatusOf(video), await StatusOf(again), await StatusOf(corrected)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" pt-BR ")]
    public async Task Only_what_waits_goes_to_the_front_of_the_queue(string? language)
    {
        var waiting = captions.Keep(video, CaptionLanguages.Portuguese, CaptionStatus.Queued);
        captions.Keep(video, "es");
        var put = new PutInQueueFront(captions, new FakeDubs(), Changes, clock);

        Assert.True((await put.HandleAsync(new PutInQueueFrontCommand(video, language, Dub: false), default)).IsSuccess);
        Assert.Equal(Now, waiting.PrioritizedAt);
        Assert.Equal(CaptionErrors.NotWaiting, (await put.HandleAsync(new PutInQueueFrontCommand(video, "es", Dub: false), default)).Error);
        Assert.Equal(CaptionErrors.NotWaiting, (await put.HandleAsync(new PutInQueueFrontCommand(video, "es", Dub: true), default)).Error);
        Assert.Equal(["begin", "captions:save", "audit:learning.video_captions.put_in_front", "commit"], scene.Journal);
    }

    [Fact]
    public async Task The_pause_shows_in_the_progress_it_answers_with()
    {
        var pause = new PauseCaptions(captions, captions.Progress, Changes, clock);

        Assert.True((await pause.HandleAsync(new PauseCaptionsCommand(true), default)).Value.Paused);
        Assert.Equal(["begin", "captions:pause", "audit:learning.caption_queue.paused", "commit"], scene.Journal);
        Assert.False((await pause.HandleAsync(new PauseCaptionsCommand(false), default)).Value.Paused);
        Assert.Equal(["learning.caption_queue.paused", "learning.caption_queue.resumed"], scene.Audit.Records.Select(line => line.Action));
    }

    private async Task<Result<VideoCaptionState>> UploadAsync(string language, string vtt, Guid? of = null)
    {
        using var content = new MemoryStream(Encoding.UTF8.GetBytes(vtt));
        return await new UploadCaptions(captions, Changes, Settings, clock)
            .HandleAsync(new UploadCaptionsCommand(of ?? video, language, content), default);
    }
}
