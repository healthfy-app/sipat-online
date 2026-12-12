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

/// <summary>Sends a piece of audio to Whisper on Workers AI and reads back its phrases.</summary>
public sealed class WorkersAiSpeechClient(HttpClient http, VideoCaptionOptions options)
{
    public async Task<IReadOnlyList<SpeechSegment>> TranscribeAsync(string audioPath, CancellationToken cancellationToken)
    {
        var audio = Convert.ToBase64String(await File.ReadAllBytesAsync(audioPath, cancellationToken));
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"https://api.cloudflare.com/client/v4/accounts/{Uri.EscapeDataString(options.AccountId)}/ai/run/{options.Model}")
        {
            Content = JsonContent.Create(new { audio, language = "pt", vad_filter = true })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiToken);
        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw WorkersAiError.From(response.StatusCode, body, DateTimeOffset.UtcNow);
        }

        var envelope = await response.Content.ReadFromJsonAsync<WhisperEnvelope>(cancellationToken);
        return envelope?.Result?.Segments ?? [];
    }

    private sealed record WhisperEnvelope([property: JsonPropertyName("result")] WhisperResult? Result);

    private sealed record WhisperResult([property: JsonPropertyName("segments")] IReadOnlyList<SpeechSegment>? Segments);
}
