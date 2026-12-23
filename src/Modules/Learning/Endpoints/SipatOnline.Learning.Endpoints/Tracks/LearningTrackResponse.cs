using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Endpoints.Tracks;

public sealed record LearningTrackResponse(
    Guid Id,
    Guid TenantId,
    Guid SipatEventId,
    string Title,
    string? Description,
    Guid? CurrentRevisionId,
    DateTimeOffset CreatedAt)
{
    public static LearningTrackResponse From(LearningTrack track) =>
        new(track.Id, track.TenantId.Value, track.SipatEventId, track.Title, track.Description, track.CurrentRevisionId, track.CreatedAt);
}
