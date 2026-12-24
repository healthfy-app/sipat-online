namespace SipatOnline.Learning.Application.Captions.Work;

/// <summary>One thing for the queue to do: the Portuguese subtitles of a video, or their translation to a language.</summary>
public sealed record CaptionJob(Guid VideoId, string Language);
