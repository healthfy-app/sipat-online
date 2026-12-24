using SipatOnline.Learning.Application.Captions.Work;
using SipatOnline.Learning.Domain.Captions;

namespace SipatOnline.Application.UnitTests.Learning.Captions;

/// <summary>The subtitles and the translations being made: what is kept with the video, and what is said of a try that went wrong.</summary>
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
        scene.Captions.Keep(video, "es", revised: true);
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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_file_a_person_sends_while_the_machine_works_stays_even_when_the_machine_fails(bool fails)
    {
        scene.Captions.Keep(video, Portuguese, vtt: Vtt);
        var spanish = scene.Captions.Keep(video, "es", CaptionStatus.Queued, vtt: null);
        scene.Engines.Meanwhile = () => spanish.ReplaceByHand("WEBVTT corregido", CaptionScene.Now);
        if (fails) scene.Engines.Wrong = new HttpRequestException("ECONNRESET");

        await CaptionAsync("es");

        Assert.Equal((CaptionStatus.Ready, "WEBVTT corregido", true, 0), (spanish.Status, spanish.Vtt, spanish.Revised, spanish.Attempts));
        Assert.DoesNotContain("translated es", scene.Log.Lines);
    }

    [Fact]
    public async Task Turned_off_while_they_are_made_again_the_subtitles_stay_off_and_nothing_is_translated()
    {
        var portuguese = scene.Captions.Keep(video, Portuguese, CaptionStatus.Queued, Vtt);
        scene.Engines.Meanwhile = () => portuguese.SetDisabled(true, CaptionScene.Now);

        await CaptionAsync(Portuguese);

        Assert.Equal((CaptionStatus.Disabled, Vtt), (portuguese.Status, portuguese.Vtt));
        Assert.Null(await scene.Captions.FindAsync(video, "es", default));
        Assert.Empty(scene.Log.Lines);
    }

    [Fact]
    public async Task With_the_portuguese_corrected_while_it_was_translated_the_translation_waits_to_be_made_again()
    {
        scene.Captions.Keep(video, Portuguese, vtt: Vtt);
        var spanish = scene.Captions.Keep(video, "es", CaptionStatus.Queued, vtt: null);
        scene.Engines.Meanwhile = () => spanish.QueueTranslation(keepRevised: true, CaptionScene.Now);

        await CaptionAsync("es");

        Assert.Equal((CaptionStatus.Queued, null), (spanish.Status, spanish.Vtt));
    }

    [Fact]
    public async Task A_file_sent_for_a_video_with_no_subtitles_yet_stays_too()
    {
        scene.Captions.Ready.Add(video);
        scene.Engines.Meanwhile = () => scene.Captions.Keep(video, Portuguese, vtt: Vtt).ReplaceByHand(Vtt, CaptionScene.Now);

        await CaptionAsync(Portuguese);

        Assert.True((await KeptAsync(Portuguese)).Revised);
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

    private Task CaptionAsync(string language) => scene.Captioning.MakeAsync(new CaptionJob(video, language), default);

    private async Task<VideoCaption> KeptAsync(string language) => (await scene.Captions.FindAsync(video, language, default))!;
}
