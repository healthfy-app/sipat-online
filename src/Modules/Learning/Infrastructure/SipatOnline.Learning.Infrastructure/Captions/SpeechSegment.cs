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

/// <summary>What Whisper said about one piece of audio: its phrases, each with the time of every word.</summary>
public sealed record SpeechSegment(
    [property: JsonPropertyName("start")] double Start,
    [property: JsonPropertyName("end")] double End,
    [property: JsonPropertyName("text")] string? Text,
    [property: JsonPropertyName("no_speech_prob")] double NoSpeechProbability,
    [property: JsonPropertyName("avg_logprob")] double AverageLogProbability,
    [property: JsonPropertyName("compression_ratio")] double CompressionRatio,
    [property: JsonPropertyName("words")] IReadOnlyList<SpeechWord>? Words);
