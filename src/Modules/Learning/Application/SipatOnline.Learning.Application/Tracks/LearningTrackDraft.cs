using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Application.Tracks;

/// <summary>A day being made: what it says and the videos of the revision no one watches yet.</summary>
public sealed record LearningTrackDraft(
    Guid TrackId,
    Guid SipatEventId,
    string Title,
    string? Description,
    Guid RevisionId,
    int RevisionNumber,
    IReadOnlyList<LearningDraftLesson> Lessons)
{
    public static LearningTrackDraft Of(LearningTrack track, LearningTrackRevision revision) => new(
        track.Id,
        track.SipatEventId,
        track.Title,
        track.Description,
        revision.Id,
        revision.RevisionNumber,
        revision.Lessons
            .Select(lesson => new LearningDraftLesson(
                lesson.Id, lesson.Title, lesson.Description, lesson.ProviderAssetReference, lesson.Position, lesson.DurationMilliseconds))
            .ToArray());
}
