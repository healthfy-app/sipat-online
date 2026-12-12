namespace SipatOnline.Learning.Application.Tracks;

public sealed record CreateTrackCommand(Guid SipatEventId, string? Title, string? Description);
