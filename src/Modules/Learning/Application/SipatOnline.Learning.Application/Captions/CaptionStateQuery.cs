namespace SipatOnline.Learning.Application.Captions;

/// <summary>Where the subtitles, the translations and the dubs of one video stand.</summary>
public sealed record CaptionStateQuery(Guid VideoId);
