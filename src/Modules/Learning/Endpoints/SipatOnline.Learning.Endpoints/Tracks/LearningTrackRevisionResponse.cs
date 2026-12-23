using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Endpoints.Tracks;

public sealed record LearningTrackRevisionResponse(
    Guid Id,
    Guid TrackId,
    int RevisionNumber,
    string Status,
    int LessonCount,
    DateTimeOffset? PublishedAt)
{
    public static LearningTrackRevisionResponse From(LearningTrackRevision revision) =>
        new(revision.Id, revision.TrackId, revision.RevisionNumber, revision.Status.ToString(), revision.Lessons.Count, revision.PublishedAt);
}
