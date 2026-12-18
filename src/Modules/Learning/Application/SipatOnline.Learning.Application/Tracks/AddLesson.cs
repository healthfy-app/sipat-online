using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Application.Tracks;

public sealed class AddLesson(LearningActor actor, ILearningStore learningStore, LearningChanges changes)
    : IUseCase<AddLessonCommand, LearningLesson>
{
    public async Task<Result<LearningLesson>> HandleAsync(AddLessonCommand command, CancellationToken cancellationToken)
    {
        var tenant = actor.Administrator();
        if (!tenant.IsSuccess)
        {
            return Result<LearningLesson>.Failure(tenant.Error);
        }

        var track = await learningStore.FindTrackAsync(tenant.Value, command.TrackId, cancellationToken);
        if (track is null)
        {
            return Result<LearningLesson>.Failure(LearningErrors.TrackNotFound);
        }

        if (await changes.RefuseAsync(track.SipatEventId, cancellationToken) is { } refused)
        {
            return Result<LearningLesson>.Failure(refused);
        }

        var revision = await learningStore.FindDraftRevisionAsync(tenant.Value, command.TrackId, cancellationToken);
        if (revision is null)
        {
            return Result<LearningLesson>.Failure(LearningErrors.DraftNotFound);
        }

        var addResult = revision.AddLesson(
            command.Title, command.Description, command.ProviderAssetReference, command.DurationMilliseconds);
        if (!addResult.IsSuccess)
        {
            return addResult;
        }

        await changes.PersistAsync(
            "learning.lesson.added",
            "learning_track",
            track.Id,
            tenant.Value,
            () => learningStore.SaveRevisionAsync(track, revision, cancellationToken),
            cancellationToken);
        return addResult;
    }
}
