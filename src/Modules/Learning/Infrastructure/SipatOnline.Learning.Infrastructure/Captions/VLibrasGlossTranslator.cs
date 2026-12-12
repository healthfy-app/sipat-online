using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>
/// Writes each sentence as the signs of Libras (the gloss the VLibras avatar plays), with the government's own
/// translator. It is asked once per video, slowly: it limits the requests of one address, and a whole factory leaves
/// through one. When it is out, each sentence is left word by word, which is what the avatar's own site signs then.
/// </summary>
public sealed partial class VLibrasGlossTranslator(HttpClient http, VideoCaptionOptions options, ILogger<VLibrasGlossTranslator> logger)
    : ITextTranslator
{
    public const string Translated = "vlibras";
    public const string WordByWord = "vlibras-word-by-word";

    private static readonly TimeSpan Pace = TimeSpan.FromMilliseconds(250);

    /// <summary>What made the last answer: the translator, or the words themselves when it was out.</summary>
    public string Engine { get; private set; } = Translated;

    public async Task<IReadOnlyList<string>> TranslateAsync(IReadOnlyList<string> sentences, string language, CancellationToken cancellationToken)
    {
        Engine = Translated;
        var glosses = new List<string>(sentences.Count);
        var translatorOut = false;
        foreach (var sentence in sentences)
        {
            string? gloss = null;
            if (!translatorOut)
            {
                try
                {
                    gloss = await AskAsync(sentence, cancellationToken);
                    await Task.Delay(Pace, cancellationToken);
                }
                catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException && !cancellationToken.IsCancellationRequested)
                {
                    if (!options.LibrasFallback)
                    {
                        throw new InvalidOperationException("O tradutor de Libras do governo (VLibras) não respondeu. Tente de novo mais tarde.", exception);
                    }

                    logger.LogWarning(exception, "The VLibras translator is out: the sentences go word by word");
                    translatorOut = true;
                }
            }

            if (string.IsNullOrWhiteSpace(gloss))
            {
                gloss = Words(sentence);
                Engine = WordByWord;
            }

            glosses.Add(gloss);
        }

        return glosses;
    }

    /// <summary>The sentence as the avatar takes it without a translation: its words, in capitals, with no punctuation.</summary>
    public static string Words(string sentence)
    {
        var words = NotWord().Replace(sentence, " ").Trim().ToUpperInvariant();
        return Spaces().Replace(words, " ") is { Length: > 0 } text ? text : "?";
    }

    private async Task<string?> AskAsync(string sentence, CancellationToken cancellationToken)
    {
        using var response = await http.PostAsJsonAsync(options.LibrasTranslatorUrl, new { text = sentence }, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"VLibras respondeu {(int)response.StatusCode}: {body[..Math.Min(body.Length, 200)]}", null, response.StatusCode);
        }

        // the answer is the gloss as plain text, or wrapped as {"traducao": "..."}
        var text = body.Trim();
        if (text.StartsWith('{'))
        {
            using var json = JsonDocument.Parse(text);
            text = json.RootElement.TryGetProperty("traducao", out var gloss) ? gloss.GetString() ?? string.Empty : string.Empty;
        }

        return Spaces().Replace(text.Trim('"'), " ").Trim();
    }

    [GeneratedRegex(@"[^\p{L}\p{N}]+")]
    private static partial Regex NotWord();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
