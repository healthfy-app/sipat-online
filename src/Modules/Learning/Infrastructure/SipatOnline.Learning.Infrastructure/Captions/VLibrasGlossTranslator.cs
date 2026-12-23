using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using SipatOnline.Learning.Application;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>
/// Writes each sentence as the signs of Libras (the gloss the VLibras avatar plays), with the government's own
/// translator. It is asked once per video, slowly: it limits the requests of one address, and a whole factory leaves
/// through one. When it is out, each sentence is left word by word, which is what the avatar's own site signs then.
/// </summary>
public sealed partial class VLibrasGlossTranslator(HttpClient http, VideoCaptionOptions options, ILogger<VLibrasGlossTranslator> logger)
    : ITextTranslator
{
    /// <summary>What made the signs: the translator.</summary>
    public const string Translated = "vlibras";

    /// <summary>What made the signs: the words themselves, for at least one sentence, because the translator was out.</summary>
    public const string WordByWord = "vlibras-word-by-word";

    public async Task<TranslatedText> TranslateAsync(IReadOnlyList<string> sentences, string language, CancellationToken cancellationToken)
    {
        var engine = Translated;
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
                    await Task.Delay(options.LibrasPace, cancellationToken);
                }
                catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException && !cancellationToken.IsCancellationRequested)
                {
                    if (!options.LibrasFallback)
                    {
                        throw new WorkFailedException("O tradutor de Libras do governo (VLibras) não respondeu. Tente de novo mais tarde.", exception);
                    }

                    logger.LogWarning(exception, "The VLibras translator is out: the sentences go word by word");
                    translatorOut = true;
                }
            }

            if (string.IsNullOrWhiteSpace(gloss))
            {
                gloss = Words(sentence);
                engine = WordByWord;
            }

            glosses.Add(gloss);
        }

        return new TranslatedText(glosses, engine);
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
