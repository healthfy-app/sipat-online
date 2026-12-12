namespace SipatOnline.Learning.Application.Tracks;

public sealed record AddLessonCommand(
    Guid TrackId,
    string? Title,
    string? Description,
    string? ProviderAssetReference,
    long DurationMilliseconds);
