namespace SipatOnline.Learning.Application.Captions.Work;

/// <summary>The whole queue waits until <paramref name="ResumeAt"/>; <paramref name="Daily"/>: the free allocation of the day is used up.</summary>
public sealed record QueueHold(DateTimeOffset ResumeAt, bool Daily);
