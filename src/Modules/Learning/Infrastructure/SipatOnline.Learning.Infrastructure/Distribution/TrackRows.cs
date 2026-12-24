using SipatOnline.Learning.Domain.Assignments;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Infrastructure.Distribution;

/// <summary>A company's days, their revisions, their videos and who was given each, as the tables have them.</summary>
internal static class TrackRows
{
    public static LearningTrackEntity ToEntity(LearningTrack track) => new()
    {
        Id = track.Id,
        TenantId = track.TenantId.Value,
        SipatEventId = track.SipatEventId,
        Title = track.Title,
        Description = track.Description,
        CurrentRevisionId = track.CurrentRevisionId,
        CreatedAt = track.CreatedAt
    };

    public static LearningTrackRevisionEntity ToEntity(LearningTrackRevision revision) => new()
    {
        Id = revision.Id,
        TenantId = revision.TenantId.Value,
        TrackId = revision.TrackId,
        RevisionNumber = revision.RevisionNumber,
        Status = revision.Status.ToString(),
        CreatedAt = revision.CreatedAt,
        PublishedAt = revision.PublishedAt
    };

    public static LearningLessonEntity ToEntity(LearningLesson lesson, Guid companyId, Guid trackId, Guid revisionId) => new()
    {
        Id = lesson.Id,
        TenantId = companyId,
        TrackId = trackId,
        RevisionId = revisionId,
        Title = lesson.Title,
        Description = lesson.Description,
        ProviderAssetReference = lesson.ProviderAssetReference,
        DurationMilliseconds = lesson.DurationMilliseconds,
        Position = lesson.Position,
        IsBonus = lesson.IsBonus
    };

    public static LearningAssignmentEntity ToEntity(LearningAssignment assignment) => new()
    {
        Id = assignment.Id,
        TenantId = assignment.TenantId.Value,
        TrackId = assignment.TrackId,
        ParticipantId = assignment.ParticipantId,
        AssignedAt = assignment.AssignedAt
    };
}
