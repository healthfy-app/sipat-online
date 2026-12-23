using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Domain.Captions;

/// <summary>A phrase heard in a piece of the sound, how sure of it the listener is, and the time of every word when it tells them.</summary>
public sealed record SpeechSegment(
    double Start,
    double End,
    string? Text,
    double NoSpeechProbability,
    double AverageLogProbability,
    double CompressionRatio,
    IReadOnlyList<SpeechWord>? Words);
