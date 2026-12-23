using SipatOnline.Learning.Domain.Captions;

namespace SipatOnline.Domain.UnitTests.Learning.Captions;

/// <summary>The subtitles read from their file, joined into sentences, and a translation cut back into cues.</summary>
public sealed class CaptionSentencesTests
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
        var cues = WebVtt.Read(Vtt);

        Assert.Equal(5, cues.Count);
        Assert.Equal(1.36, cues[0].Start, 3);
        Assert.Equal(4.82, cues[0].End, 3);
        Assert.Equal("Olá, eu sou o professor e hoje eu vim falar com vocês sobre gestão de", cues[0].Text);
    }

    [Fact]
    public void A_file_with_no_cue_reads_as_empty()
    {
        Assert.Empty(WebVtt.Read("isto não é uma legenda"));
        Assert.Empty(WebVtt.Read(null));
    }

    [Fact]
    public void Short_times_tags_and_windows_lines_are_understood()
    {
        var cues = WebVtt.Read("WEBVTT\r\n\r\n1\r\n00:02,5 --> 00:04.000 line:80%\r\n<v Ana>Bom <b>dia</b>.\r\n");

        var cue = Assert.Single(cues);
        Assert.Equal(2.5, cue.Start, 3);
        Assert.Equal("Bom dia.", cue.Text);
    }

    [Fact]
    public void Cues_are_joined_until_the_phrase_ends_or_the_speaker_pauses()
    {
        var sentences = CaptionSentences.Join(WebVtt.Read(Vtt));

        Assert.Equal(4, sentences.Count);
        Assert.Equal("Olá, eu sou o professor e hoje eu vim falar com vocês sobre gestão de recursos hídricos.", sentences[0].Text);
        Assert.Equal(1.36, sentences[0].Start, 3);
        Assert.Equal(5.92, sentences[0].End, 3);
        Assert.Equal("sem ponto no fim", sentences[2].Text);
    }

    [Fact]
    public void A_short_translation_is_one_cue_in_the_time_of_the_sentence()
    {
        var cue = Assert.Single(CaptionSentences.Cut(new CaptionSentence(6.22, 7.5, "Quanto vale um copo d'água?"), "¿Cuánto vale un vaso de agua?"));

        Assert.Equal(6.22, cue.Start, 3);
        Assert.Equal(7.5, cue.End, 3);
    }

    [Fact]
    public void A_long_translation_is_cut_into_cues_that_fit_two_lines_and_fill_the_time()
    {
        var text = string.Join(' ', Enumerable.Repeat("palabra", 40));
        var cues = CaptionSentences.Cut(new CaptionSentence(10, 30, "x"), text);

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
        var sentences = CaptionSentences.Join(WebVtt.Read(Vtt));
        var vtt = WebVtt.Write(CaptionSentences.Translated(
            sentences, ["Hola, soy el profesor.", "¿Cuánto vale un vaso de agua?", "sin punto", "después de una pausa"]));

        Assert.StartsWith("WEBVTT", vtt);
        Assert.Contains("00:00:01.360 --> 00:00:05.920\nHola, soy el profesor.", vtt);
        Assert.Equal(4, WebVtt.Read(vtt).Count);
    }
}
