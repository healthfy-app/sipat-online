using System.Text.Json;
using SipatOnline.Learning.Application;

namespace SipatOnline.Learning.Infrastructure.Dubs;

/// <summary>Speaks with Deepgram Aura-2 on Cloudflare Workers AI: the account and the token the subtitles already use.</summary>
public sealed class WorkersAiSpeechSynthesizer(
    HttpClient http, VideoCaptionOptions account, VideoDubOptions options, TimeProvider clock) : ISpeechSynthesizer
{
    public string SpeakerOf(string voice) => voice == DubVoices.Male ? options.MaleSpeaker : options.Speaker;

    public async Task SynthesizeAsync(string text, string language, string speaker, string path, CancellationToken cancellationToken)
    {
        using var response = await http.RunAsync(
            account, clock, $"@cf/deepgram/aura-2-{language}", new { text, speaker, encoding = "mp3" }, cancellationToken);
        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        // the sound itself, or (some gateways) a JSON envelope with it in base64
        if (response.Content.Headers.ContentType?.MediaType == "application/json") bytes = Unwrap(bytes);
        if (bytes.Length == 0) throw new WorkFailedException(CaptionEngineErrors.NoSound);

        await File.WriteAllBytesAsync(path, bytes, cancellationToken);
    }

    private static byte[] Unwrap(byte[] body)
    {
        using var envelope = JsonDocument.Parse(body);
        var audio = envelope.RootElement.TryGetProperty("result", out var result) && result.ValueKind == JsonValueKind.Object
            && result.TryGetProperty("audio", out var encoded) ? encoded.GetString() : null;
        return string.IsNullOrEmpty(audio) ? throw new WorkFailedException(CaptionEngineErrors.NoSound) : Convert.FromBase64String(audio);
    }
}
