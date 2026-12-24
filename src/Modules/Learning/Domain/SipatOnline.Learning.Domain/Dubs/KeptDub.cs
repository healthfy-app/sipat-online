namespace SipatOnline.Learning.Domain.Dubs;

/// <summary>The dub of a video in one language as it is kept; <see cref="VideoDub"/> says what each value means.</summary>
public sealed record KeptDub(
    string Status,
    string? Error,
    int Attempts,
    string? Speaker,
    string? Voice,
    int Characters,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? PrioritizedAt);
