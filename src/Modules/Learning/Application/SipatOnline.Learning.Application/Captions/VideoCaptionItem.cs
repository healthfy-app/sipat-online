namespace SipatOnline.Learning.Application.Captions;

/// <summary>One video in the breakdown of the subtitles queue; <paramref name="Status"/> as in <see cref="VideoCaptionState"/>.</summary>
public sealed record VideoCaptionItem(
    Guid VideoId,
    string Title,
    long DurationMilliseconds,
    string Status,
    string? Error,
    int Attempts,
    DateTimeOffset? UpdatedAt);
