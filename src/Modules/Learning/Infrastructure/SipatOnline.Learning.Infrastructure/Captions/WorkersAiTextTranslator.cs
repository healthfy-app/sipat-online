using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace SipatOnline.Learning.Infrastructure.Captions;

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
            throw WorkersAiError.From(response.StatusCode, body, DateTimeOffset.UtcNow);
        }

        return JsonSerializer.Deserialize<Envelope>(body)?.Result?.Response;
    }

    private sealed record Envelope([property: JsonPropertyName("result")] Answer? Result);

    private sealed record Answer([property: JsonPropertyName("response")] string? Response);
}
