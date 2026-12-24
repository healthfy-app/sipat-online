namespace SipatOnline.Learning.Application.Captions.Work;

/// <summary>An item put at the front of the queue, and when: the first one put there goes first.</summary>
public sealed record FrontJob(CaptionJob Job, DateTimeOffset At);
