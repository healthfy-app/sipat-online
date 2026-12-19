using SipatOnline.Learning.Infrastructure.Captions;
using SipatOnline.Infrastructure.Learning;

namespace SipatOnline.IntegrationTests;

/// <summary>The rules of the translated subtitles that need no database: sentences, the cut back into cues, the model's answer.</summary>
public sealed class CaptionTranslationTests
{
    private const string Vtt = """
        WEBVTT

        00:00:01.360 --> 00:00:04.820
        Olá, eu sou o professor e hoje
        eu vim falar com vocês sobre gestão de

        00:00:04.820 --> 00:00:05.920
        recursos hídricos.

        00:00:06.220 --> 00:00:07.500
        Quanto vale um copo d'água?

        00:00:10.000 --> 00:00:11.000
        sem ponto no fim

        00:00:13.000 --> 00:00:14.000
        depois de uma pausa
        """;

    [Fact]
    public void Cues_are_read_with_their_text_in_one_line()
    {
        var cues = CaptionSentences.Parse(Vtt);

        Assert.Equal(5, cues.Count);
        Assert.Equal(1.36, cues[0].Start, 3);
        Assert.Equal(4.82, cues[0].End, 3);
        Assert.Equal("Olá, eu sou o professor e hoje eu vim falar com vocês sobre gestão de", cues[0].Text);
    }

    [Fact]
    public void A_file_with_no_cue_reads_as_empty()
    {
        Assert.Empty(CaptionSentences.Parse("isto não é uma legenda"));
        Assert.Empty(CaptionSentences.Parse(null));
    }

    [Fact]
    public void Short_times_tags_and_windows_lines_are_understood()
    {
        var cues = CaptionSentences.Parse("WEBVTT\r\n\r\n1\r\n00:02,5 --> 00:04.000 line:80%\r\n<v Ana>Bom <b>dia</b>.\r\n");

        var cue = Assert.Single(cues);
        Assert.Equal(2.5, cue.Start, 3);
        Assert.Equal("Bom dia.", cue.Text);
    }

    [Fact]
    public void Cues_are_joined_until_the_phrase_ends_or_the_speaker_pauses()
    {
        var sentences = CaptionSentences.Build(CaptionSentences.Parse(Vtt));

        Assert.Equal(4, sentences.Count);
        Assert.Equal("Olá, eu sou o professor e hoje eu vim falar com vocês sobre gestão de recursos hídricos.", sentences[0].Text);
        Assert.Equal(1.36, sentences[0].Start, 3);
        Assert.Equal(5.92, sentences[0].End, 3);
        Assert.Equal("sem ponto no fim", sentences[2].Text);
    }

    [Fact]
    public void A_short_translation_is_one_cue_in_the_time_of_the_sentence()
    {
        var cue = Assert.Single(CaptionSentences.Recut(new CaptionSentence(6.22, 7.5, "Quanto vale um copo d'água?"), "¿Cuánto vale un vaso de agua?"));

        Assert.Equal(6.22, cue.Start, 3);
        Assert.Equal(7.5, cue.End, 3);
    }

    [Fact]
    public void A_long_translation_is_cut_into_cues_that_fit_two_lines_and_fill_the_time()
    {
        var text = string.Join(' ', Enumerable.Repeat("palabra", 40));
        var cues = CaptionSentences.Recut(new CaptionSentence(10, 30, "x"), text);

        Assert.True(cues.Count >= 4);
        Assert.All(cues, cue => Assert.True(cue.Text.Length <= CaptionCues.LineLength * 2));
        Assert.Equal(10, cues[0].Start, 3);
        Assert.Equal(30, cues[^1].End, 3);
        for (var index = 1; index < cues.Count; index++) Assert.Equal(cues[index - 1].End, cues[index].Start, 3);
        Assert.Equal(text, string.Join(' ', cues.Select(cue => cue.Text)));
    }

    [Fact]
    public void The_translated_file_keeps_the_times_of_the_original()
    {
        var sentences = CaptionSentences.Build(CaptionSentences.Parse(Vtt));
        var vtt = CaptionSentences.ToVtt(sentences, ["Hola, soy el profesor.", "¿Cuánto vale un vaso de agua?", "sin punto", "después de una pausa"]);

        Assert.StartsWith("WEBVTT", vtt);
        Assert.Contains("00:00:01.360 --> 00:00:05.920\nHola, soy el profesor.", vtt);
        Assert.Equal(4, CaptionSentences.Parse(vtt).Count);
    }

    [Fact]
    public void The_answer_of_the_model_is_read_by_its_numbers()
    {
        var read = TranslationFormat.Read("Here you go:\n2| dos\n1| uno\n 3 | tres | y más\n", 3);

        Assert.Equal(["uno", "dos", "tres | y más"], read);
    }

    [Theory]
    [InlineData("1| uno\n3| tres")]
    [InlineData("1| uno\n2|   \n3| tres")]
    [InlineData("")]
    public void An_incomplete_answer_is_refused(string reply)
    {
        Assert.Throws<InvalidOperationException>(() => TranslationFormat.Read(reply, 3));
    }

    [Fact]
    public void Only_the_languages_we_translate_to_are_configured()
    {
        Assert.Equal(["es", "libras"], new VideoCaptionOptions().Languages);
        Assert.Equal(["es", "en"], new VideoCaptionOptions { TranslateTo = " es, en ,fr,es" }.Languages);
        Assert.Empty(new VideoCaptionOptions { TranslateTo = "" }.Languages);
    }
}
