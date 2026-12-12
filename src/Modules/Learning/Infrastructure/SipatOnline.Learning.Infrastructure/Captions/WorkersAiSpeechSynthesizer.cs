using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.Extensions.Logging;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>Speaks with Deepgram Aura-2 on Cloudflare Workers AI: the account and the token the subtitles already use.</summary>
public sealed class WorkersAiSpeechSynthesizer(HttpClient http, VideoCaptionOptions options) : ISpeechSynthesizer
{
    public string SpeakerOf(string voice) => voice == PlatformVideoDubEntity.Male ? options.DubMaleSpeaker : options.DubSpeaker;

    public async Task SynthesizeAsync(string text, string language, string speaker, string path, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"https://api.cloudflare.com/client/v4/accounts/{Uri.EscapeDataString(options.AccountId)}/ai/run/@cf/deepgram/aura-2-{language}")
        {
            Content = JsonContent.Create(new { text, speaker, encoding = "mp3" })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiToken);
        using var response = await http.SendAsync(request, cancellationToken);
        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = Encoding.UTF8.GetString(bytes);
            throw WorkersAiError.From(response.StatusCode, body, DateTimeOffset.UtcNow);
        }

        // the sound itself, or (some gateways) a JSON envelope with it in base64
        if (response.Content.Headers.ContentType?.MediaType == "application/json")
        {
            using var envelope = JsonDocument.Parse(bytes);
            var audio = envelope.RootElement.TryGetProperty("result", out var result) && result.ValueKind == JsonValueKind.Object
                && result.TryGetProperty("audio", out var encoded) ? encoded.GetString() : null;
            bytes = string.IsNullOrEmpty(audio)
                ? throw new InvalidOperationException("A voz não devolveu áudio.")
                : Convert.FromBase64String(audio);
        }

        if (bytes.Length == 0) throw new InvalidOperationException("A voz não devolveu áudio.");
        await File.WriteAllBytesAsync(path, bytes, cancellationToken);
    }
}
