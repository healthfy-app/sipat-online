using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>Translates with an open model on Cloudflare Workers AI: the account and the token the subtitles already use.</summary>
public sealed class WorkersAiTextTranslator(HttpClient http, VideoCaptionOptions options, TimeProvider clock) : ITextTranslator
{
    public string Engine => options.TranslationModel;

    public async Task<IReadOnlyList<string>> TranslateAsync(IReadOnlyList<string> sentences, string language, CancellationToken cancellationToken)
    {
        var translated = new List<string>(sentences.Count);
        foreach (var batch in sentences.Chunk(TranslationFormat.BatchSize))
            translated.AddRange(await BatchAsync(batch, language, cancellationToken));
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
