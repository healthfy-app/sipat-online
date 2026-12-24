using SipatOnline.Application.UnitTests.Learning.Captions;
using SipatOnline.Learning.Application.Captions;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Dubs;

namespace SipatOnline.Application.UnitTests.Learning.Dubs;

/// <summary>The dubs being made: what is spoken, what is kept with the video, and what is said of a try that went wrong.</summary>
public sealed class DubMakingTests
{
    private const string Vtt =
        "WEBVTT\n\n00:00:01.000 --> 00:00:03.000\nUse sempre\n\n00:00:03.000 --> 00:00:04.000\no capacete.\n\n00:00:05.000 --> 00:00:07.000\nE a luva.\n\n";

    private readonly Guid video = Guid.NewGuid();
    private readonly CaptionScene scene = new();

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

    /// <summary>A dub asked for in a man's voice, with the subtitles it is spoken from.</summary>
    private VideoDub Asked(string language, string? subtitles)
    {
        var dub = new VideoDub(video, language) { Voice = DubVoices.Male };
        scene.Dubs.Add(dub);
        if (subtitles is not null) scene.Dubs.Subtitles[(video, language)] = subtitles;
        return dub;
    }
}
