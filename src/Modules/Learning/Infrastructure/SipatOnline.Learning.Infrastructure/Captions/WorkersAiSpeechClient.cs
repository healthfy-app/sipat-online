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
using SipatOnline.Learning.Domain.Captions;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>Sends a piece of audio to Whisper on Workers AI and reads back its phrases.</summary>
public sealed class WorkersAiSpeechClient(HttpClient http, VideoCaptionOptions options, TimeProvider clock)
{
    public async Task<IReadOnlyList<SpeechSegment>> TranscribeAsync(string audioPath, CancellationToken cancellationToken)
    {
        var audio = Convert.ToBase64String(await File.ReadAllBytesAsync(audioPath, cancellationToken));
        using var response = await http.RunAsync(options, clock, options.Model, new { audio, language = "pt", vad_filter = true }, cancellationToken);
        var envelope = await response.Content.ReadFromJsonAsync<Envelope>(cancellationToken);
        return envelope?.Result?.Segments?.Select(segment => segment.ToSegment()).ToList() ?? [];
    }

    private sealed record Envelope([property: JsonPropertyName("result")] Answer? Result);

    private sealed record Answer([property: JsonPropertyName("segments")] IReadOnlyList<Segment>? Segments);

    private sealed record Segment(
        [property: JsonPropertyName("start")] double Start,
        [property: JsonPropertyName("end")] double End,
        [property: JsonPropertyName("text")] string? Text,
        [property: JsonPropertyName("no_speech_prob")] double NoSpeechProbability,
        [property: JsonPropertyName("avg_logprob")] double AverageLogProbability,
        [property: JsonPropertyName("compression_ratio")] double CompressionRatio,
        [property: JsonPropertyName("words")] IReadOnlyList<Word>? Words)
    {
        public SpeechSegment ToSegment() => new(
            Start, End, Text, NoSpeechProbability, AverageLogProbability, CompressionRatio,
            Words?.Select(word => new SpeechWord(word.Text, word.Start, word.End)).ToList());
    }

    private sealed record Word(
        [property: JsonPropertyName("word")] string Text,
        [property: JsonPropertyName("start")] double Start,
        [property: JsonPropertyName("end")] double End);
}
