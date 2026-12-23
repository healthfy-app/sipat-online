using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Domain.Captions;

/// <summary>The WebVTT files the subtitles are kept in: read cue by cue, and written the way the player wants them.</summary>
public static partial class WebVtt
{
    /// <summary>The cues of a file, each with its text in one line. Notes, styles and cue names are ignored.</summary>
    public static IReadOnlyList<CaptionCue> Read(string? vtt)
    {
        var cues = new List<CaptionCue>();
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
            if (words.Length > 0 && end > start) cues.Add(new CaptionCue(start, end, words));
        }

        return cues;
    }

    public static string Write(IReadOnlyList<CaptionCue> cues)
    {
        var text = new StringBuilder("WEBVTT\n\n");
        foreach (var cue in cues)
        {
            text.Append(Time(cue.Start)).Append(" --> ").Append(Time(cue.End)).Append('\n')
                .Append(Wrap(cue.Text)).Append("\n\n");
        }

        return text.ToString();
    }

    /// <summary>A file somebody sent, written again our way whatever their editor did to its lines; null when it has no cue to show.</summary>
    public static string? Normalize(string vtt) => Read(vtt) is { Count: > 0 } cues ? Write(cues) : null;

    /// <summary>One line, or two of about the same length broken at a space.</summary>
    private static string Wrap(string text)
    {
        if (text.Length <= CaptionCues.LineLength) return text;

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
