using SipatOnline.Learning.Application.Captions;
using SipatOnline.Learning.Domain.Captions;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Captions;

/// <summary>The subtitles, the translations and the dubs being made: what is kept with the video, and what is said of a try that went wrong.</summary>
public sealed class CaptionMakingTests
{
    private const string Portuguese = CaptionLanguages.Portuguese;
    private const string Vtt =
        "WEBVTT\n\n00:00:01.000 --> 00:00:03.000\nUse sempre\n\n00:00:03.000 --> 00:00:04.000\no capacete.\n\n00:00:05.000 --> 00:00:07.000\nE a luva.\n\n";

    private readonly Guid video = Guid.NewGuid();
    private readonly CaptionScene scene = new();

    [Fact]
    public async Task What_is_said_becomes_the_subtitles_and_the_other_languages_are_made_again_but_the_corrected_one()
    {
        scene.Captions.Keep(video, Portuguese, CaptionStatus.Queued, vtt: null);
        scene.Captions.Keep(video, "es").Revised = true;
        scene.Engines.Said = "Use sempre o capacete.";

        await CaptionAsync(Portuguese);

        var made = await KeptAsync(Portuguese);
        Assert.Equal((CaptionStatus.Ready, "WEBVTT\n\n00:00:00.000 --> 00:00:04.000\nUse sempre o capacete.\n\n"), (made.Status, made.Vtt));
        Assert.Equal(
            (CaptionStatus.Ready, CaptionStatus.Queued), ((await KeptAsync("es")).Status, (await KeptAsync(CaptionLanguages.SignLanguage)).Status));
        Assert.Equal(["captioned"], scene.Log.Lines);
    }

    [Fact]
    public async Task A_video_nobody_speaks_in_is_kept_as_such_and_has_nothing_to_translate()
    {
        scene.Captions.Ready.Add(video);
        scene.Engines.Said = "Música";

        await CaptionAsync(Portuguese);

        var made = await KeptAsync(Portuguese);
        Assert.Equal((CaptionStatus.Empty, null), (made.Status, made.Vtt));
        Assert.Null(await scene.Captions.FindAsync(video, "es", default));
        Assert.Equal(["no speech"], scene.Log.Lines);
    }

    [Fact]
    public async Task A_translation_is_made_of_whole_sentences_and_kept_in_their_times()
    {
        scene.Captions.Keep(video, Portuguese, vtt: Vtt);

        await CaptionAsync("es");

        Assert.Equal(["Use sempre o capacete.", "E a luva."], scene.Engines.Sent);
        var made = await KeptAsync("es");
        Assert.Equal((CaptionStatus.Ready, "es-engine"), (made.Status, made.Engine));
        Assert.Equal(
            "WEBVTT\n\n00:00:01.000 --> 00:00:04.000\n(es) Use sempre o capacete.\n\n00:00:05.000 --> 00:00:07.000\n(es) E a luva.\n\n", made.Vtt);
    }

    [Theory]
    [InlineData(CaptionStatus.Queued, null, "O vídeo não tem legenda em português para traduzir.")]
    [InlineData(CaptionStatus.Disabled, Vtt, "O vídeo não tem legenda em português para traduzir.")]
    [InlineData(CaptionStatus.Ready, "WEBVTT", "A legenda em português está vazia.")]
    public async Task With_nothing_to_translate_the_panel_says_why(string status, string? vtt, string told)
    {
        scene.Captions.Keep(video, Portuguese, status, vtt);

        await CaptionAsync("es");

        var tried = await KeptAsync("es");
        Assert.Equal((CaptionStatus.Failed, told, 1), (tried.Status, tried.Error, tried.Attempts));
    }

    [Theory]
    [InlineData(Portuguese, "Não foi possível fazer a legenda deste vídeo agora. Tente de novo mais tarde.")]
    [InlineData("es", "Não foi possível traduzir a legenda agora. Tente de novo mais tarde.")]
    public async Task An_engine_that_breaks_is_told_in_words_and_what_there_was_stays(string language, string told)
    {
        scene.Captions.Keep(video, Portuguese, vtt: Vtt);
        scene.Captions.Keep(video, "es", vtt: Vtt);
        scene.Engines.Wrong = new HttpRequestException("ECONNRESET");

        await CaptionAsync(language);

        var tried = await KeptAsync(language);
        Assert.Equal((CaptionStatus.Failed, told, 1, Vtt), (tried.Status, tried.Error, tried.Attempts, tried.Vtt));
        // the technical cause goes to the log
        Assert.Equal([scene.Engines.Wrong], scene.Log.Causes);
    }

    [Fact]
    public async Task A_translation_of_a_video_deleted_meanwhile_is_not_kept()
    {
        scene.Captions.Keep(video, Portuguese, vtt: Vtt);
        scene.Engines.Meanwhile = () => scene.Captions.Delete(video);

        await CaptionAsync("es");

        Assert.Null(await scene.Captions.FindAsync(video, "es", default));
    }

    [Fact]
    public async Task Subtitles_of_a_video_deleted_meanwhile_send_nothing_to_be_translated()
    {
        scene.Captions.Keep(video, Portuguese, CaptionStatus.Queued, vtt: null);
        scene.Engines.Meanwhile = () => scene.Captions.Delete(video);

        await CaptionAsync(Portuguese);

        foreach (var language in new[] { Portuguese, "es", CaptionLanguages.SignLanguage })
            Assert.Null(await scene.Captions.FindAsync(video, language, default));
        Assert.Empty(scene.Log.Lines);
    }

    [Fact]
    public async Task The_sound_of_a_video_deleted_while_it_was_dubbed_goes_with_it()
    {
        Asked("es", Vtt);
        scene.Studio.Meanwhile = () => scene.Dubs.Delete(video);

        await scene.Dubbing.MakeAsync(new CaptionJob(video, "es"), default);

        Assert.NotNull(scene.Studio.Sound);
        Assert.Equal(["storage:delete"], scene.Files);
        Assert.Empty(scene.Log.Lines);
    }

    [Fact]
    public async Task The_files_of_a_video_that_is_still_there_are_never_deleted()
    {
        Asked("es", Vtt);
        // the line of the dub is gone, and the video is not
        scene.Studio.Meanwhile = () => scene.Dubs.Kept.Clear();

        await scene.Dubbing.MakeAsync(new CaptionJob(video, "es"), default);

        Assert.Empty(scene.Files);
    }

    [Fact]
    public async Task A_dub_speaks_each_sentence_in_the_voice_asked_for_at_the_time_of_the_original()
    {
        var dub = Asked("es", Vtt);

        await scene.Dubbing.MakeAsync(new CaptionJob(video, "es"), default);

        Assert.Equal([("Use sempre o capacete.", "es", "speaker-male"), ("E a luva.", "es", "speaker-male")], scene.Studio.Spoken);
        Assert.Equal((video, VideoRendition.DubEs), (scene.Studio.Sound!.Value.Video, scene.Studio.Sound.Value.Rendition));
        Assert.Equal([new DubPlace(1, 1), new DubPlace(5, 1)], scene.Studio.Sound.Value.Places);
        // the voice is billed by the characters of the sentences
        Assert.Equal((DubStatus.Ready, "speaker-male", 31), (dub.Status, dub.Speaker, dub.Characters));
        Assert.Equal(["dubbed es"], scene.Log.Lines);
        Assert.False(scene.Studio.Recording);
    }

    [Fact]
    public async Task A_sentence_too_long_for_its_time_is_sped_up_no_more_than_the_settings_let()
    {
        Asked("es", Vtt);
        scene.Studio.SecondsPerSentence = 10;

        await scene.Dubbing.MakeAsync(new CaptionJob(video, "es"), default);

        Assert.Equal([1.5, 1], scene.Studio.Sound!.Value.Places.Select(place => place.Tempo));
    }

    [Theory]
    [InlineData("es", null, "O vídeo não tem legenda neste idioma para dublar.")]
    [InlineData("es", "WEBVTT", "A legenda deste idioma está vazia.")]
    [InlineData("en", Vtt, "Não há voz para este idioma.")]
    public async Task With_nothing_to_speak_or_no_voice_for_it_the_panel_says_why(string language, string? vtt, string told)
    {
        var dub = Asked(language, vtt);

        await scene.Dubbing.MakeAsync(new CaptionJob(video, language), default);

        Assert.Equal((DubStatus.Failed, told, 1), (dub.Status, dub.Error, dub.Attempts));
        Assert.Empty(scene.Studio.Spoken);
    }

    [Fact]
    public async Task A_voice_that_breaks_is_told_in_words_and_the_sound_there_was_stays()
    {
        var dub = Asked("es", Vtt);
        dub.Speaker = "speaker-female";
        scene.Studio.Wrong = new HttpRequestException("ECONNRESET");

        await scene.Dubbing.MakeAsync(new CaptionJob(video, "es"), default);

        Assert.Equal(
            (DubStatus.Failed, "Não foi possível fazer a dublagem agora. Tente de novo mais tarde.", 1, true),
            (dub.Status, dub.Error, dub.Attempts, dub.HasAudio));
        Assert.Equal([scene.Studio.Wrong], scene.Log.Causes);
        // nothing half made is kept, nor the files of the work
        Assert.Equal((null, false), (scene.Studio.Sound, scene.Studio.Recording));
    }

    private Task CaptionAsync(string language) => scene.Captioning.MakeAsync(new CaptionJob(video, language), default);

    private async Task<VideoCaption> KeptAsync(string language) => (await scene.Captions.FindAsync(video, language, default))!;

    /// <summary>A dub asked for in a man's voice, with the subtitles it is spoken from.</summary>
    private VideoDub Asked(string language, string? subtitles)
    {
        var dub = new VideoDub(video, language) { Voice = DubVoices.Male };
        scene.Dubs.Add(dub);
        if (subtitles is not null) scene.Dubs.Subtitles[(video, language)] = subtitles;
        return dub;
    }
}
