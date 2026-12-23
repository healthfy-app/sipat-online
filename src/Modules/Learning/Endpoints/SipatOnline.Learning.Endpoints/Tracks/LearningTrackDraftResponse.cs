using SipatOnline.Learning.Application.Tracks;

namespace SipatOnline.Learning.Endpoints.Tracks;

public sealed record LearningTrackDraftResponse(
    Guid TrackId,
    Guid SipatEventId,
    string Title,
    string? Description,
    Guid RevisionId,
    int RevisionNumber,
    IReadOnlyList<LearningDraftLessonResponse> Lessons)
{
    public static LearningTrackDraftResponse From(LearningTrackDraft draft) => new(
        draft.TrackId,
        draft.SipatEventId,
        draft.Title,
        draft.Description,
        draft.RevisionId,
        draft.RevisionNumber,
        draft.Lessons
            .Select(lesson => new LearningDraftLessonResponse(
                lesson.Id, lesson.Title, lesson.Description, lesson.ProviderAssetReference, lesson.Position, lesson.DurationMilliseconds))
            .ToArray());
}
