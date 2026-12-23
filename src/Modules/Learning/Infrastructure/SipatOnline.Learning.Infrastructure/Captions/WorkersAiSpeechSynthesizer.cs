using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Dubs;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>Speaks with Deepgram Aura-2 on Cloudflare Workers AI: the account and the token the subtitles already use.</summary>
public sealed class WorkersAiSpeechSynthesizer(HttpClient http, VideoCaptionOptions options, TimeProvider clock) : ISpeechSynthesizer
{
    private const string NoSound = "A voz não devolveu áudio.";

    public string SpeakerOf(string voice) => voice == DubVoices.Male ? options.DubMaleSpeaker : options.DubSpeaker;

    public async Task SynthesizeAsync(string text, string language, string speaker, string path, CancellationToken cancellationToken)
    {
        using var response = await http.RunAsync(
            options, clock, $"@cf/deepgram/aura-2-{language}", new { text, speaker, encoding = "mp3" }, cancellationToken);
        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        // the sound itself, or (some gateways) a JSON envelope with it in base64
        if (response.Content.Headers.ContentType?.MediaType == "application/json") bytes = Unwrap(bytes);
        if (bytes.Length == 0) throw new InvalidOperationException(NoSound);

        await File.WriteAllBytesAsync(path, bytes, cancellationToken);
    }

    private static byte[] Unwrap(byte[] body)
    {
        using var envelope = JsonDocument.Parse(body);
        var audio = envelope.RootElement.TryGetProperty("result", out var result) && result.ValueKind == JsonValueKind.Object
            && result.TryGetProperty("audio", out var encoded) ? encoded.GetString() : null;
        return string.IsNullOrEmpty(audio) ? throw new InvalidOperationException(NoSound) : Convert.FromBase64String(audio);
    }
}
