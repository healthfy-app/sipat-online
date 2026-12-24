using System.Globalization;
using SipatOnline.Learning.Domain.Captions;

namespace SipatOnline.Domain.UnitTests.Learning.Captions;

/// <summary>What was heard in a video cut into subtitles people have time to read, and a file somebody sent written our way.</summary>
public sealed class CaptionCuesTests
{
    [Fact]
    public void A_pause_of_more_than_a_second_ends_the_subtitle() =>
        Assert.Equal(
            ["0-2 Use luva", "3.01-4.01 Sempre"],
            Shown(CaptionCues.FromSpeech(Heard(Phrase(new("Use", 0, 0.5), new("luva", 1.5, 2), new("Sempre", 3.01, 3.5))))));

    [Theory]
    [InlineData("Use sempre capacete.", 2)]
    [InlineData("Quem usa o capacete?", 2)]
    [InlineData("Usem todos capacete!", 2)]
    [InlineData("Quando for trabalhar,", 1)]
    // too short to be read alone: it goes with the next one
    [InlineData("Usem sempre o boné.", 1)]
    public void A_sentence_that_ended_leaves_the_next_one_to_another_subtitle(string sentence, int subtitles) =>
        Assert.Equal(subtitles, CaptionCues.FromSpeech(Heard(Said($"{sentence} Agora", 0.2))).Count);

    [Fact]
    public void A_subtitle_holds_two_lines_and_six_seconds_at_most()
    {
        var full = string.Join(' ', Enumerable.Repeat("luva", 17));
        Assert.Equal(CaptionCues.CueLength, full.Length);

        Assert.Equal([full, "luva"], CaptionCues.FromSpeech(Heard(Said($"{full} luva", 0.3))).Select(cue => cue.Text));
        Assert.Equal(["0-6 um dois três", "6-8 quatro"], Shown(CaptionCues.FromSpeech(Heard(Said("um dois três quatro", 2)))));
    }

    [Fact]
    public void A_short_subtitle_stays_a_second_unless_the_next_one_is_already_there() =>
        Assert.Equal(
            ["10-10.6 Pare.", "10.6-12 Olhe.", "14-15 Siga."],
            Shown(CaptionCues.FromSpeech(Heard(
                Phrase(new SpeechWord("Pare.", 10, 10.2)), Phrase(new SpeechWord("Olhe.", 10.6, 12)), Phrase(new SpeechWord("Siga.", 14, 14.1))))));

    [Fact]
    public void Each_piece_of_the_sound_is_at_its_place_in_the_video()
    {
        var speech = new HeardSpeech([[Phrase(new SpeechWord("Um.", 1, 3))], [], [Phrase(new SpeechWord("Três.", 1, 3))]], PieceSeconds: 600);

        Assert.Equal(["1-3 Um.", "1201-1203 Três."], Shown(CaptionCues.FromSpeech(speech)));
    }

    [Fact]
    public void Without_the_time_of_each_word_the_whole_phrase_is_the_subtitle() =>
        Assert.Equal(["2-5 Use sempre o capacete."], Shown(CaptionCues.FromSpeech(Heard(new SpeechSegment(2, 5, " Use sempre o capacete. ", 0, 0, 1, null)))));

    [Fact]
    public void Without_the_time_of_each_word_a_long_phrase_is_cut_all_the_same()
    {
        var full = string.Join(' ', Enumerable.Repeat("luva", 17));

        Assert.Equal(
            [$"0-3.4 {full}", "3.4-4.4 luva luva"],
            Shown(CaptionCues.FromSpeech(Heard(new SpeechSegment(0, 3.8, $"{full} luva luva", 0, 0, 1, null)))));
    }

    [Fact]
    public void What_is_not_speech_is_left_out() =>
        Assert.Equal(["4-6 Bom dia."], Shown(CaptionCues.FromSpeech(Heard(Said("Música", 4), Phrase(new SpeechWord("Bom", 4, 5), new SpeechWord("dia.", 5, 6))))));

    [Theory]
    [InlineData("Música")]
    [InlineData("musica")]
    [InlineData("[♪ Aplausos ♪]")]
    [InlineData("(risos)")]
    [InlineData("Silêncio.")]
    [InlineData("Legendas pela comunidade")]
    [InlineData("Legendas pela comunidade Amara.org")]
    [InlineData("Transcrição e Legendas Pedro Negri")]
    [InlineData("Legenda: Maria da Silva.")]
    [InlineData("legendas por amara.org")]
    [InlineData("Transcrição automática")]
    [InlineData("Legenda")]
    [InlineData("Legendado por Adriana Zanotto")]
    [InlineData("Legendagem: Adriana Zanotto")]
    [InlineData("Legendas em português - Brasil")]
    [InlineData("Legendas criadas pela comunidade Amara.org")]
    [InlineData("Legenda e tradução: Pedro Negri")]
    [InlineData("Transcrição feita por Pedro Negri")]
    [InlineData("Legendas por Pedro Negri, Ana Souza")]
    [InlineData("LEGENDAS PELA COMUNIDADE WWW.AMARA.ORG")]
    [InlineData("  ")]
    [InlineData(null)]
    public void A_label_of_the_background_is_not_speech(string? text) => Assert.False(CaptionCues.IsSpeech(new SpeechSegment(0, 1, text, 0, 0, 1, null)));

    [Theory]
    [InlineData("Legenda do mapa de risco: o vermelho é o perigo maior.")]
    [InlineData("Legendas de segurança ficam ao lado da máquina.")]
    [InlineData("Transcrição de tudo o que foi dito fica no mural.")]
    [InlineData("Legenda por cores ajuda quem chega.")]
    [InlineData("Legenda das cores.")]
    [InlineData("Transcrição da NR-35.")]
    [InlineData("Música alta atrapalha o aviso.")]
    public void A_sentence_that_starts_like_a_label_is_speech(string text) => Assert.True(CaptionCues.IsSpeech(new SpeechSegment(0, 1, text, 0, 0, 1, null)));

    [Theory]
    [InlineData(0.6, -1.5, 2.4, true)]
    [InlineData(0.9, -1.0, 1, true)]
    // the listener itself takes it for silence, and is not sure of the words
    [InlineData(0.61, -1.01, 1, false)]
    // the same words over and over
    [InlineData(0, 0, 2.41, false)]
    public void A_phrase_counts_unless_the_listener_doubts_it(double silence, double sure, double repeated, bool speech) =>
        Assert.Equal(speech, CaptionCues.IsSpeech(new SpeechSegment(0, 1, "A música alta atrapalha o aviso.", silence, sure, repeated, null)));

    [Fact]
    public void A_file_somebody_sent_is_written_again_our_way() =>
        Assert.Equal(
            """
            WEBVTT

            00:00:01.500 --> 00:00:04.250
            Use o capacete na obra inteira,
            até na hora do almoço.

            01:02:03.000 --> 01:02:05.000
            Confira o cinto antes de subir no andaime.


            """.ReplaceLineEndings("\n"),
            WebVtt.Normalize(
                "1\r\n00:01,5 --> 00:04,25 align:start\r\n<i>Use o capacete</i>\r\nna obra inteira, até na hora\r\ndo   almoço.\r\n\r\n" +
                "2\r\n01:02:03,000 --> 01:02:05,000\r\nConfira o cinto antes\r\nde subir no andaime.\r\n"));

    [Theory]
    [InlineData("")]
    [InlineData("isto não é uma legenda")]
    [InlineData("WEBVTT\n\n00:00:01.000 --> 00:00:02.000\n\n")]
    public void A_file_with_nothing_to_show_is_not_a_subtitle(string sent) => Assert.Null(WebVtt.Normalize(sent));

    private static HeardSpeech Heard(params SpeechSegment[] phrases) => new([phrases], PieceSeconds: 600);

    private static SpeechSegment Phrase(params SpeechWord[] words) =>
        new(words[0].Start, words[^1].End, string.Join(' ', words.Select(word => word.Word)), 0, 0, 1, words);

    /// <summary>A phrase from the beginning of the video, each word as long as the others and right after the one before.</summary>
    private static SpeechSegment Said(string text, double secondsPerWord) =>
        Phrase([.. text.Split(' ').Select((word, index) => new SpeechWord(word, index * secondsPerWord, (index + 1) * secondsPerWord))]);

    private static string[] Shown(IEnumerable<CaptionCue> cues) =>
        [.. cues.Select(cue => string.Create(CultureInfo.InvariantCulture, $"{cue.Start:0.##}-{cue.End:0.##} {cue.Text}"))];
}
