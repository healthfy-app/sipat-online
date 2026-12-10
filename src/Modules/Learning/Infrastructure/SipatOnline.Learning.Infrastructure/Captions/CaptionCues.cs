using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>Turns Whisper's phrases into subtitles people can read: two short lines at most, a few seconds each.</summary>
public static partial class CaptionCues
{
    public const int LineLength = 42;
    private const int CueLength = LineLength * 2;
    private const double LongestCue = 6.0;
    private const double PauseBreak = 1.0;

    public sealed record Cue(double Start, double End, string Text);

    /// <summary>
    /// The cues of the whole video. <paramref name="pieces"/> are the transcriptions of the audio pieces in order, each
    /// starting at its index times <paramref name="pieceSeconds"/>. Music and silence Whisper put into words are dropped.
    /// </summary>
    public static IReadOnlyList<Cue> Build(IReadOnlyList<IReadOnlyList<SpeechSegment>> pieces, double pieceSeconds)
    {
        var cues = new List<Cue>();
        for (var index = 0; index < pieces.Count; index++)
        {
            var offset = index * pieceSeconds;
            foreach (var segment in pieces[index].Where(IsSpeech))
            {
                var words = segment.Words is { Count: > 0 }
                    ? segment.Words.Where(word => !string.IsNullOrWhiteSpace(word.Word)).ToList()
                    : [new SpeechWord(segment.Text ?? string.Empty, segment.Start, segment.End)];
                AddCues(cues, words, offset);
            }
        }

        return cues;
    }

    public static string ToVtt(IReadOnlyList<Cue> cues)
    {
        var text = new StringBuilder("WEBVTT\n\n");
        foreach (var cue in cues)
        {
            text.Append(Time(cue.Start)).Append(" --> ").Append(Time(cue.End)).Append('\n')
                .Append(Wrap(cue.Text)).Append("\n\n");
        }

        return text.ToString();
    }

    /// <summary>
    /// False for what is not speech: a phrase Whisper itself thinks is silence, a loop of the same words, or a label of
    /// the background ("Música", "Aplausos") it writes over music.
    /// </summary>
    public static bool IsSpeech(SpeechSegment segment)
    {
        var text = segment.Text?.Trim() ?? string.Empty;
        if (text.Length == 0 || NoiseLabel().IsMatch(text))
        {
            return false;
        }

        if (segment.NoSpeechProbability > 0.6 && segment.AverageLogProbability < -1.0)
        {
            return false;
        }

        return segment.CompressionRatio <= 2.4;
    }

    private static void AddCues(List<Cue> cues, List<SpeechWord> words, double offset)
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
                if (tooLong || gap > PauseBreak || sentenceEnded)
                {
                    Flush(cues, current, offset);
                }
            }

            current.Add(word);
        }

        Flush(cues, current, offset);
    }

    private static void Flush(List<Cue> cues, List<SpeechWord> words, double offset)
    {
        if (words.Count == 0)
        {
            return;
        }

        var start = offset + words[0].Start;
        // a cue stays at least a second, without running into the next phrase
        var end = Math.Max(offset + words[^1].End, start + 1.0);
        if (cues.Count > 0 && cues[^1].End > start)
        {
            cues[^1] = cues[^1] with { End = start };
        }

        cues.Add(new Cue(start, end, Join(words)));
        words.Clear();
    }

    private static string Join(IEnumerable<SpeechWord> words) =>
        string.Join(' ', words.Select(word => word.Word.Trim())).Trim();

    /// <summary>One line, or two of about the same length broken at a space.</summary>
    private static string Wrap(string text)
    {
        if (text.Length <= LineLength)
        {
            return text;
        }

        var middle = text.Length / 2;
        var before = text.LastIndexOf(' ', middle);
        var after = text.IndexOf(' ', middle);
        var cut = before < 0 ? after : after < 0 ? before : middle - before <= after - middle ? before : after;
        return cut <= 0 ? text : $"{text[..cut]}\n{text[(cut + 1)..]}";
    }

    private static string Time(double seconds)
    {
        var time = TimeSpan.FromMilliseconds(Math.Round(Math.Max(0, seconds) * 1000));
        return string.Create(CultureInfo.InvariantCulture, $"{(int)time.TotalHours:00}:{time.Minutes:00}:{time.Seconds:00}.{time.Milliseconds:000}");
    }

    [GeneratedRegex(@"^[\s\[\(\*♪.,!-]*(m[úu]sica|aplausos|risos|sil[êe]ncio|legendas?.*|transcri[çc][ãa]o.*)[\s\]\)\*♪.,!-]*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NoiseLabel();
}
