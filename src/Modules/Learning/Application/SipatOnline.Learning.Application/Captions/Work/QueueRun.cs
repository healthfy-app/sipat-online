namespace SipatOnline.Learning.Application.Captions.Work;

/// <summary>What the queue is making right now: of which video, since when, and what: a language of the subtitles, or <see cref="QueuedWork.Dubbing"/>.</summary>
public sealed record QueueRun(Guid VideoId, DateTimeOffset StartedAt, string Doing);
