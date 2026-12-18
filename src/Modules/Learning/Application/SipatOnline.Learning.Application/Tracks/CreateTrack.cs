using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Application.Tracks;

public sealed class CreateTrack(LearningActor actor, ILearningStore learningStore, LearningChanges changes, TimeProvider timeProvider)
    : IUseCase<CreateTrackCommand, LearningTrack>
{
    public async Task<Result<LearningTrack>> HandleAsync(CreateTrackCommand command, CancellationToken cancellationToken)
    {
        var tenant = actor.Administrator();
        if (!tenant.IsSuccess)
        {
            return Result<LearningTrack>.Failure(tenant.Error);
        }

        if (!await learningStore.SipatBelongsToTenantAsync(tenant.Value, command.SipatEventId, cancellationToken))
        {
            return Result<LearningTrack>.Failure(LearningErrors.SipatNotFound);
        }

        if (await changes.RefuseAsync(command.SipatEventId, cancellationToken) is { } refused)
        {
            return Result<LearningTrack>.Failure(refused);
        }

        var trackResult = LearningTrack.Create(
            tenant.Value, command.SipatEventId, command.Title, command.Description, timeProvider.GetUtcNow());
        if (!trackResult.IsSuccess)
        {
            return Result<LearningTrack>.Failure(trackResult.Error);
        }

        var revisionResult = LearningTrackRevision.CreateDraft(trackResult.Value.Id, tenant.Value, 1, timeProvider.GetUtcNow());
        if (!revisionResult.IsSuccess)
        {
            return Result<LearningTrack>.Failure(revisionResult.Error);
        }

        await changes.PersistAsync(
            "learning.track.created",
            "learning_track",
            trackResult.Value.Id,
            tenant.Value,
            () => learningStore.CreateTrackAsync(trackResult.Value, revisionResult.Value, cancellationToken),
            cancellationToken);
        return trackResult;
    }
}
