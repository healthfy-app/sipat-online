namespace SipatOnline.Learning.Application.Captions;

/// <summary>The subtitles of a video in one language as they are kept, without the file itself.</summary>
public sealed record CaptionRow(
    string Language, string Status, bool HasVtt, string? Error, DateTimeOffset UpdatedAt, bool Revised, string? Engine);
