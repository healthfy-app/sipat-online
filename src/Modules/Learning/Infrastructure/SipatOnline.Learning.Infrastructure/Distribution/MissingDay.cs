namespace SipatOnline.Learning.Infrastructure.Distribution;

/// <summary>A day of a live training that a participant should have and does not, with its training.</summary>
public sealed record MissingDay(Guid TrackId, Guid SipatId, string SipatTitle, Guid ParticipantId);
