namespace SipatOnline.Learning.Application.Distribution;

/// <summary>A day of a training after it was delivered, and what that did.</summary>
public sealed record DeliveredTrack(Guid TrackId, DayOutcome Outcome);
