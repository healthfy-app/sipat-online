namespace SipatOnline.Learning.Application.Captions;

/// <summary>The dub of one video in one language; <paramref name="HasAudio"/>: there is sound to play (old, while a new one is made).</summary>
public sealed record VideoDubState(string Language, string Label, string Status, bool HasAudio, string? Error, string? Speaker, string Voice);
