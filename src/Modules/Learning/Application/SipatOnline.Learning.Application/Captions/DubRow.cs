namespace SipatOnline.Learning.Application.Captions;

/// <summary>The dub of a video in one language as it is kept: who spoke it (null while there is no sound) and what it was asked in.</summary>
public sealed record DubRow(string Language, string Status, string? Error, string? Speaker, string? Voice);
