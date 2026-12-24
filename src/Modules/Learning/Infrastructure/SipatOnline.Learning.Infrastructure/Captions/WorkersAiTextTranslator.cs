using System.Net.Http.Json;
using System.Text.Json.Serialization;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Captions.Translations;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>Translates with an open model on Cloudflare Workers AI: the account and the token the subtitles already use.</summary>
public sealed class WorkersAiTextTranslator(HttpClient http, VideoCaptionOptions options, TimeProvider clock) : ITextTranslator
{
    public async Task<TranslatedText> TranslateAsync(IReadOnlyList<string> sentences, string language, CancellationToken cancellationToken)
    {
        var translated = new List<string>(sentences.Count);
        foreach (var batch in sentences.Chunk(TranslationFormat.BatchSize))
            translated.AddRange(await BatchAsync(batch, language, cancellationToken));
        return new TranslatedText(translated, options.TranslationModel);
    }

    /// <summary>One request; a broken answer is asked for once more before giving up.</summary>
    private async Task<IReadOnlyList<string>> BatchAsync(string[] batch, string language, CancellationToken cancellationToken)
    {
        var reply = await AskAsync(batch, language, cancellationToken);
        try
        {
            return TranslationFormat.Read(reply, batch.Length);
        }
        catch (WorkFailedException)
        {
            return TranslationFormat.Read(await AskAsync(batch, language, cancellationToken), batch.Length);
        }
    }

    private async Task<string?> AskAsync(string[] batch, string language, CancellationToken cancellationToken)
    {
        var question = new
        {
            messages = new object[]
            {
                new { role = "system", content = TranslationFormat.Instructions(language) },
                new { role = "user", content = TranslationFormat.Numbered(batch) }
            },
            max_tokens = 4096,
            temperature = 0.2
        };
        using var response = await http.RunAsync(options, clock, options.TranslationModel, question, cancellationToken);
        return (await response.Content.ReadFromJsonAsync<Envelope>(cancellationToken))?.Result?.Response;
    }

    private sealed record Envelope([property: JsonPropertyName("result")] Answer? Result);

    private sealed record Answer([property: JsonPropertyName("response")] string? Response);
}
