using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>
/// How the subtitles queue behaves: whether there is an engine to make them, how long a failed try waits, how many tries a
/// video gets, whether every ready video is captioned by itself, and the languages each Portuguese subtitle is translated to.
/// </summary>
public sealed record CaptionQueueSettings(
    bool Configured,
    TimeSpan RetryAfter,
    int MaximumAttempts,
    bool AutoCaption,
    IReadOnlyList<string> Languages);
