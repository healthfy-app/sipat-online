namespace SipatOnline.Learning.Domain.Captions;

/// <summary>The subtitles of a video in one language as they are kept; <see cref="VideoCaption"/> says what each value means.</summary>
public sealed record KeptCaption(
    string Status,
    string? Vtt,
    string? Error,
    int Attempts,
    string? Engine,
    bool Revised,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? PrioritizedAt);
