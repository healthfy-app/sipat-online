using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>What is asked of the model and how its answer is read: numbered lines in, the same numbered lines out.</summary>
public static partial class TranslationFormat
{
    /// <summary>Sentences per request: enough context to translate well, small enough to never be cut short.</summary>
    public const int BatchSize = 40;

    public static string LanguageName(string language) => language switch
    {
        "es" => "Latin American Spanish",
        "en" => "English",
        _ => language
    };

    public static string Instructions(string language) =>
        $"You translate the subtitles of Brazilian workplace-safety training videos from Portuguese to {LanguageName(language)}. " +
        "The lines are consecutive sentences of one talk, written from the speech by a machine: when a word is clearly a " +
        "mishearing, translate what the speaker meant. Translate naturally, the way a native instructor would say it, and keep " +
        "it about as long as the original. Keep names of people and companies. Brazilian terms with no equivalent (CIPA, NR-12, " +
        "SIPAT, DDS) stay as they are. Answer with exactly one line per input line, in the same order, each as `number| translation`, " +
        "and nothing else.";

    public static string Numbered(IReadOnlyList<string> sentences) =>
        string.Join('\n', sentences.Select((sentence, index) => $"{index + 1}| {sentence}"));

    /// <summary>The translations in order. Throws when a line is missing, empty or out of place: a half answer is no answer.</summary>
    public static IReadOnlyList<string> Read(string? reply, int count)
    {
        var found = new string?[count];
        foreach (var line in (reply ?? string.Empty).Split('\n'))
        {
            var match = Line().Match(line);
            if (!match.Success) continue;
            var number = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
            if (number >= 1 && number <= count) found[number - 1] ??= match.Groups[2].Value.Trim();
        }

        var missing = Array.FindIndex(found, string.IsNullOrWhiteSpace);
        if (missing >= 0)
        {
            throw new InvalidOperationException($"A tradução voltou incompleta: falta a frase {missing + 1} de {count}.");
        }

        return found!;
    }

    [GeneratedRegex(@"^\s*(\d+)\s*\|\s*(.+)$")]
    private static partial Regex Line();
}
