using System.Text;
using System.Text.RegularExpressions;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Domain.Captions;

/// <summary>
/// Joins subtitles back into sentences and cuts a translated sentence into cues again. A cue is a piece of screen, not
/// a piece of meaning: translating cue by cue breaks the phrase in the middle, so the unit is the sentence.
/// </summary>
public static partial class CaptionSentences
{
    private const int LongestSentence = 300;

    /// <summary>Cues joined until the phrase ends (. ? !), the speaker pauses over a second, or it gets too long.</summary>
    public static IReadOnlyList<CaptionSentence> Join(IReadOnlyList<CaptionCue> cues)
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
            if (last || ended || cues[index + 1].Start - cue.End > CaptionCues.PauseBreak || text.Length >= LongestSentence)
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
    public static IReadOnlyList<CaptionCue> Cut(CaptionSentence sentence, string translated)
    {
        var text = Spaces().Replace(translated, " ").Trim();
        if (text.Length == 0) return [];

        var parts = Parts(text);
        var cues = new List<CaptionCue>(parts.Count);
        var total = (double)parts.Sum(part => part.Length);
        var duration = sentence.End - sentence.Start;
        var at = sentence.Start;
        for (var index = 0; index < parts.Count; index++)
        {
            var until = index == parts.Count - 1 ? sentence.End : at + duration * parts[index].Length / total;
            cues.Add(new CaptionCue(at, until, parts[index]));
            at = until;
        }

        return cues;
    }

    /// <summary>The cues of a translation: sentence by sentence, in the times of the original.</summary>
    public static IReadOnlyList<CaptionCue> Translated(IReadOnlyList<CaptionSentence> sentences, IReadOnlyList<string> translations) =>
        sentences.SelectMany((sentence, index) => Cut(sentence, translations[index])).ToList();

    /// <summary>The text in pieces of about the same size, none longer than a cue, broken at spaces.</summary>
    private static List<string> Parts(string text)
    {
        var count = (int)Math.Ceiling(text.Length / (double)CaptionCues.CueLength);
        var target = Math.Min(CaptionCues.CueLength, (int)Math.Ceiling(text.Length / (double)count) + 8);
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
        return parts;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
