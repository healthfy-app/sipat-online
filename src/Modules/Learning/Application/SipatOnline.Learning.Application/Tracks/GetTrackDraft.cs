using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Tracks;

public sealed class GetTrackDraft(LearningActor actor, ILearningStore learningStore) : IUseCase<TrackDraftQuery, LearningTrackDraft>
{
    public async Task<Result<LearningTrackDraft>> HandleAsync(TrackDraftQuery query, CancellationToken cancellationToken)
    {
        var tenant = actor.Administrator();
        if (!tenant.IsSuccess)
        {
            return Result<LearningTrackDraft>.Failure(tenant.Error);
        }

        var track = await learningStore.FindTrackAsync(tenant.Value, query.TrackId, cancellationToken);
        var revision = track is null
            ? null
            : await learningStore.FindDraftRevisionAsync(tenant.Value, query.TrackId, cancellationToken);
        if (track is null || revision is null)
        {
            return Result<LearningTrackDraft>.Failure(LearningErrors.DraftNotFound);
        }

        return Result<LearningTrackDraft>.Success(new LearningTrackDraft(
            track.Id,
            track.SipatEventId,
            track.Title,
            track.Description,
            revision.Id,
            revision.RevisionNumber,
            revision.Lessons
                .Select(lesson => new LearningDraftLesson(
                    lesson.Id,
                    lesson.Title,
                    lesson.Description,
                    lesson.ProviderAssetReference,
                    lesson.Position,
                    lesson.DurationMilliseconds))
                .ToArray()));
    }
}
