using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>
/// Reads subtitles back into sentences and cuts a translated sentence into cues again. A cue is a piece of screen, not
/// a piece of meaning: translating cue by cue breaks the phrase in the middle, so the unit is the sentence.
/// </summary>
public static partial class CaptionSentences
{
    private const double PauseBreak = 1.0;
    private const int LongestSentence = 300;
    private const int CueLength = CaptionCues.LineLength * 2;

    /// <summary>The cues of a WebVTT file, each with its text in one line. Notes, styles and cue names are ignored.</summary>
    public static IReadOnlyList<CaptionCues.Cue> Parse(string? vtt)
    {
        var cues = new List<CaptionCues.Cue>();
        if (string.IsNullOrWhiteSpace(vtt)) return cues;
        var lines = vtt.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
        for (var index = 0; index < lines.Length; index++)
        {
            var match = Timing().Match(lines[index]);
            if (!match.Success) continue;
            var text = new StringBuilder();
            while (index + 1 < lines.Length && !string.IsNullOrWhiteSpace(lines[index + 1]) && !Timing().IsMatch(lines[index + 1]))
            {
                if (text.Length > 0) text.Append(' ');
                text.Append(Tag().Replace(lines[++index], string.Empty).Trim());
            }

            var start = Seconds(match.Groups[1].Value);
            var end = Seconds(match.Groups[2].Value);
            var words = Spaces().Replace(text.ToString(), " ").Trim();
            if (words.Length > 0 && end > start) cues.Add(new CaptionCues.Cue(start, end, words));
        }

        return cues;
    }

    /// <summary>Cues joined until the phrase ends (. ? !), the speaker pauses over a second, or it gets too long.</summary>
    public static IReadOnlyList<CaptionSentence> Build(IReadOnlyList<CaptionCues.Cue> cues)
    {
        var sentences = new List<CaptionSentence>();
        var text = new StringBuilder();
        double start = 0, end = 0;
        for (var index = 0; index < cues.Count; index++)
        {
            var cue = cues[index];
            if (text.Length == 0) start = cue.Start;
            else text.Append(' ');
            text.Append(cue.Text);
            end = cue.End;
            var last = index == cues.Count - 1;
            var ended = ".?!".Contains(cue.Text[^1], StringComparison.Ordinal);
            if (last || ended || cues[index + 1].Start - cue.End > PauseBreak || text.Length >= LongestSentence)
            {
                sentences.Add(new CaptionSentence(start, end, text.ToString()));
                text.Clear();
            }
        }

        return sentences;
    }

    /// <summary>
    /// The translated sentence back on the screen, inside the time of the original one: cues of two lines at most,
    /// of about the same size, each lasting in proportion to its length.
    /// </summary>
    public static IReadOnlyList<CaptionCues.Cue> Recut(CaptionSentence sentence, string translated)
    {
        var text = Spaces().Replace(translated, " ").Trim();
        if (text.Length == 0) return [];
        var count = (int)Math.Ceiling(text.Length / (double)CueLength);
        var target = Math.Min(CueLength, (int)Math.Ceiling(text.Length / (double)count) + 8);
        var parts = new List<string>();
        var current = new StringBuilder();
        foreach (var word in text.Split(' '))
        {
            if (current.Length > 0 && current.Length + 1 + word.Length > target)
            {
                parts.Add(current.ToString());
                current.Clear();
            }

            if (current.Length > 0) current.Append(' ');
            current.Append(word);
        }

        parts.Add(current.ToString());
        var cues = new List<CaptionCues.Cue>(parts.Count);
        var total = (double)parts.Sum(part => part.Length);
        var duration = sentence.End - sentence.Start;
        var at = sentence.Start;
        for (var index = 0; index < parts.Count; index++)
        {
            var until = index == parts.Count - 1 ? sentence.End : at + duration * parts[index].Length / total;
            cues.Add(new CaptionCues.Cue(at, until, parts[index]));
            at = until;
        }

        return cues;
    }

    /// <summary>The WebVTT of the translation: sentence by sentence, in the times of the original.</summary>
    public static string ToVtt(IReadOnlyList<CaptionSentence> sentences, IReadOnlyList<string> translations) =>
        CaptionCues.ToVtt(sentences.SelectMany((sentence, index) => Recut(sentence, translations[index])).ToList());

    private static double Seconds(string time)
    {
        var parts = time.Replace(',', '.').Split(':');
        var seconds = 0.0;
        foreach (var part in parts) seconds = seconds * 60 + double.Parse(part, CultureInfo.InvariantCulture);
        return seconds;
    }

    [GeneratedRegex(@"^\s*((?:\d+:)?\d{1,2}:\d{2}[.,]\d{1,3})\s+-->\s+((?:\d+:)?\d{1,2}:\d{2}[.,]\d{1,3})")]
    private static partial Regex Timing();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex Tag();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
