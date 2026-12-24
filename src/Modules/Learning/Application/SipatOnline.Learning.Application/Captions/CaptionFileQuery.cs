namespace SipatOnline.Learning.Application.Captions;

/// <summary>The file of the subtitles in one language, turned off or not.</summary>
public sealed record CaptionFileQuery(Guid VideoId, string Language);
