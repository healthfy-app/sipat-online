namespace SipatOnline.Learning.Application.Captions;

/// <summary>How many videos have their subtitles in one language in one state.</summary>
public sealed record CaptionCount(string Language, string Status, int Videos);
