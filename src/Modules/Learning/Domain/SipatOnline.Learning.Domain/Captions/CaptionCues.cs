using System.Text.RegularExpressions;

namespace SipatOnline.Learning.Domain.Captions;

/// <summary>Turns the phrases heard into subtitles people can read: two short lines at most, a few seconds each.</summary>
public static partial class CaptionCues
{
    public const int LineLength = 42;

    /// <summary>The most a cue holds: two lines.</summary>
    public const int CueLength = LineLength * 2;

    /// <summary>A silence longer than this, in seconds, ends a cue (and a sentence).</summary>
    public const double PauseBreak = 1.0;

    private const double LongestCue = 6.0;

    /// <summary>The cues of the whole video. Music and silence put into words are dropped.</summary>
    public static IReadOnlyList<CaptionCue> FromSpeech(HeardSpeech speech)
    {
        var cues = new List<CaptionCue>();
        for (var index = 0; index < speech.Pieces.Count; index++)
        {
            var offset = index * speech.PieceSeconds;
            foreach (var segment in speech.Pieces[index].Where(IsSpeech)) AddCues(cues, WordsOf(segment), offset);
        }

        return cues;
    }

    /// <summary>
    /// False for what is not speech: a phrase the listener itself thinks is silence, a loop of the same words, or what it
    /// writes over music: a label of the background ("Música", "Aplausos") or the credit of a subtitle it learned from
    /// ("Legendas pela comunidade Amara.org"). A sentence about a subtitle is speech.
    /// </summary>
    public static bool IsSpeech(SpeechSegment segment)
    {
        var text = segment.Text?.Trim() ?? string.Empty;
        if (text.Length == 0 || NoiseLabel().IsMatch(text)) return false;
        if (segment.NoSpeechProbability > 0.6 && segment.AverageLogProbability < -1.0) return false;

        return segment.CompressionRatio <= 2.4;
    }

    /// <summary>
    /// The words of a phrase with their times. When only the phrase has one, its words share it by their length, so that a
    /// long phrase is cut into subtitles like any other.
    /// </summary>
    private static List<SpeechWord> WordsOf(SpeechSegment segment)
    {
        if (segment.Words is { Count: > 0 }) return [.. segment.Words.Where(word => !string.IsNullOrWhiteSpace(word.Word))];

        var words = (segment.Text ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var perLetter = (segment.End - segment.Start) / Math.Max(1, words.Sum(word => word.Length));
        var (timed, said) = (new List<SpeechWord>(words.Length), 0);
        foreach (var word in words)
        {
            timed.Add(new SpeechWord(word, segment.Start + said * perLetter, segment.Start + (said + word.Length) * perLetter));
            said += word.Length;
        }

        return timed;
    }

    private static void AddCues(List<CaptionCue> cues, List<SpeechWord> words, double offset)
    {
        var current = new List<SpeechWord>();
        foreach (var word in words)
        {
            if (current.Count > 0)
            {
                var text = Join(current);
                var gap = word.Start - current[^1].End;
                var tooLong = text.Length + word.Word.Trim().Length + 1 > CueLength || word.End - current[0].Start > LongestCue;
                var sentenceEnded = text.Length >= 20 && ".?!".Contains(text[^1], StringComparison.Ordinal);
                if (tooLong || gap > PauseBreak || sentenceEnded) Flush(cues, current, offset);
            }

            current.Add(word);
        }

        Flush(cues, current, offset);
    }

    private static void Flush(List<CaptionCue> cues, List<SpeechWord> words, double offset)
    {
        if (words.Count == 0) return;

        var start = offset + words[0].Start;
        // a cue stays at least a second, without running into the next phrase
        var end = Math.Max(offset + words[^1].End, start + 1.0);
        if (cues.Count > 0 && cues[^1].End > start) cues[^1] = cues[^1] with { End = start };

        cues.Add(new CaptionCue(start, end, Join(words)));
        words.Clear();
    }

    private static string Join(IEnumerable<SpeechWord> words) =>
        string.Join(' ', words.Select(word => word.Word.Trim())).Trim();

    // a credit is the word and whom it thanks: by whom, and names (a capital letter or an address), with no sentence after it
    [GeneratedRegex(
        """
        ^[\s\[\(\*♪.,!-]*
        (?:m[úu]sica|aplausos|risos|sil[êe]ncio
          |(?:legendas?|transcri[çc][ãa]o)(?:\s+e\s+(?:legendas?|transcri[çc][ãa]o))?(?:\s+autom[áa]ticas?)?\s*:?
           (?:\s*(?:por|pel[ao])(?:\s+comunidade)?)?
           (?:\s*\b(?:d[aeo]s?\s+)?(?:(?-i:\p{Lu})[\p{L}\d.]*|[\w-]+\.(?:org|com)(?:\.br)?))*)
        [\s\]\)\*♪.,!-]*$
        """, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex NoiseLabel();
}
