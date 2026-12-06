using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace SipatOnline.Infrastructure.Learning;

/// <summary>One whole sentence of the speech, with the time it takes: what is translated (and, later, dubbed).</summary>
public sealed record CaptionSentence(double Start, double End, string Text);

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

/// <summary>Who translates the sentences. One engine today; another (the Claude API, say) plugs in here.</summary>
public interface ITextTranslator
{
    /// <summary>Stored with each translation, so it is known what made it.</summary>
    string Engine { get; }

    /// <summary>The same sentences, in the same order, in <paramref name="language"/>.</summary>
    Task<IReadOnlyList<string>> TranslateAsync(IReadOnlyList<string> sentences, string language, CancellationToken cancellationToken);
}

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

/// <summary>Translates with an open model on Cloudflare Workers AI: the account and the token the subtitles already use.</summary>
public sealed class WorkersAiTextTranslator(HttpClient http, VideoCaptionOptions options) : ITextTranslator
{
    public string Engine => options.TranslationModel;

    public async Task<IReadOnlyList<string>> TranslateAsync(IReadOnlyList<string> sentences, string language, CancellationToken cancellationToken)
    {
        var translated = new List<string>(sentences.Count);
        foreach (var batch in sentences.Chunk(TranslationFormat.BatchSize))
        {
            translated.AddRange(await BatchAsync(batch, language, cancellationToken));
        }

        return translated;
    }

    /// <summary>One request; a broken answer is asked for once more before giving up.</summary>
    private async Task<IReadOnlyList<string>> BatchAsync(string[] batch, string language, CancellationToken cancellationToken)
    {
        try
        {
            return TranslationFormat.Read(await AskAsync(batch, language, cancellationToken), batch.Length);
        }
        catch (InvalidOperationException)
        {
            return TranslationFormat.Read(await AskAsync(batch, language, cancellationToken), batch.Length);
        }
    }

    private async Task<string?> AskAsync(string[] batch, string language, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"https://api.cloudflare.com/client/v4/accounts/{Uri.EscapeDataString(options.AccountId)}/ai/run/{options.TranslationModel}")
        {
            Content = JsonContent.Create(new
            {
                messages = new object[]
                {
                    new { role = "system", content = TranslationFormat.Instructions(language) },
                    new { role = "user", content = TranslationFormat.Numbered(batch) }
                },
                max_tokens = 4096,
                temperature = 0.2
            })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiToken);
        using var response = await http.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Workers AI respondeu {(int)response.StatusCode}: {body[..Math.Min(body.Length, 300)]}", null, response.StatusCode);
        }

        return JsonSerializer.Deserialize<Envelope>(body)?.Result?.Response;
    }

    private sealed record Envelope([property: JsonPropertyName("result")] Answer? Result);

    private sealed record Answer([property: JsonPropertyName("response")] string? Response);
}
