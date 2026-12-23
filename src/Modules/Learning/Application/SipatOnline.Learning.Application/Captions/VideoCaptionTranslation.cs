namespace SipatOnline.Learning.Application.Captions;

/// <summary>The subtitles of one video in another language; <paramref name="Revised"/>: corrected by a person.</summary>
public sealed record VideoCaptionTranslation(
    string Language, string Label, string Status, bool HasCaptions, string? Error, bool Revised, string? Engine);
