namespace SipatOnline.Learning.Application.Captions;

/// <summary>
/// How the subtitles queue behaves: how long a failed try waits, how many tries a video gets, whether every ready video
/// is captioned by itself, and the languages each Portuguese subtitle is translated to.
/// </summary>
public sealed record CaptionQueueSettings(
    TimeSpan RetryAfter,
    int MaximumAttempts,
    bool AutoCaption,
    IReadOnlyList<string> Languages);
