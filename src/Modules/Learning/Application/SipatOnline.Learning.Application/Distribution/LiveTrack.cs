namespace SipatOnline.Learning.Application.Distribution;

/// <summary>A day of a published training that is not over, with its training.</summary>
public sealed record LiveTrack(Guid TrackId, Guid SipatId, string SipatTitle);
