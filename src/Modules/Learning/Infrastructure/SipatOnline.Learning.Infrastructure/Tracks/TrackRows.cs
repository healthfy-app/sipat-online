using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Assignments;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Infrastructure.Tracks;

/// <summary>A company's days, their revisions, their videos and who was given each, between the tables and the module.</summary>
internal static class TrackRows
{
    public static LearningTrack ToDomain(LearningTrackEntity row) =>
        LearningTrack.Reconstitute(row.Id, new TenantId(row.TenantId), row.SipatEventId, row.Title, row.Description, row.CurrentRevisionId, row.CreatedAt)
            .Kept("track", row.Id);

    public static LearningTrackRevision ToDomain(LearningTrackRevisionEntity row, IReadOnlyList<LearningLesson> lessons) =>
        LearningTrackRevision.Reconstitute(row.Id, row.TrackId, new TenantId(row.TenantId), row.RevisionNumber, row.CreatedAt, row.PublishedAt, lessons)
            .Kept("revision", row.Id);

    public static LearningLesson ToDomain(LearningLessonEntity row) =>
        LearningLesson.Reconstitute(row.Id, row.Title, row.Description, row.ProviderAssetReference, row.DurationMilliseconds, row.Position, row.IsBonus)
            .Kept("lesson", row.Id);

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

    public static LearningLessonEntity ToEntity(LearningLesson lesson, LearningTrackRevision revision, string? sectionTitle = null) =>
        ToEntity(lesson, revision.TenantId.Value, revision.TrackId, revision.Id, sectionTitle);

    public static LearningLessonEntity ToEntity(LearningLesson lesson, Guid companyId, Guid trackId, Guid revisionId, string? sectionTitle) => new()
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
        IsBonus = lesson.IsBonus,
        SectionTitle = sectionTitle
    };

    public static LearningAssignmentEntity ToEntity(LearningAssignment assignment) => new()
    {
        Id = assignment.Id,
        TenantId = assignment.TenantId.Value,
        TrackId = assignment.TrackId,
        ParticipantId = assignment.ParticipantId,
        AssignedAt = assignment.AssignedAt,
        RevokedAt = assignment.RevokedAt
    };
}
