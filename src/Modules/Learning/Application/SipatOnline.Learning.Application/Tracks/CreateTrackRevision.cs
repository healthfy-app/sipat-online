using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Application.Tracks;

public sealed class CreateTrackRevision(LearningActor actor, ILearningStore learningStore, LearningChanges changes, TimeProvider timeProvider)
    : IUseCase<CreateTrackRevisionCommand, LearningTrackRevision>
{
    public async Task<Result<LearningTrackRevision>> HandleAsync(CreateTrackRevisionCommand command, CancellationToken cancellationToken)
    {
        var tenant = actor.Administrator();
        if (!tenant.IsSuccess)
        {
            return Result<LearningTrackRevision>.Failure(tenant.Error);
        }

        var track = await learningStore.FindTrackAsync(tenant.Value, command.TrackId, cancellationToken);
        if (track is null)
        {
            return Result<LearningTrackRevision>.Failure(LearningErrors.TrackNotFound);
        }

        if (await changes.RefuseAsync(track.SipatEventId, cancellationToken) is { } refused)
        {
            return Result<LearningTrackRevision>.Failure(refused);
        }

        var current = await learningStore.FindCurrentRevisionAsync(tenant.Value, command.TrackId, cancellationToken);
        if (current is null)
        {
            return Result<LearningTrackRevision>.Failure(LearningErrors.PublishedRevisionNotFound);
        }

        if (await learningStore.FindDraftRevisionAsync(tenant.Value, command.TrackId, cancellationToken) is not null)
        {
            return Result<LearningTrackRevision>.Failure(LearningErrors.DraftExists);
        }

        var draftResult = current.CreateNextDraft(timeProvider.GetUtcNow());
        if (!draftResult.IsSuccess)
        {
            return draftResult;
        }

        await changes.PersistAsync(
            "learning.track.revision_created",
            "learning_track",
            command.TrackId,
            tenant.Value,
            () => learningStore.AddRevisionAsync(draftResult.Value, cancellationToken),
            cancellationToken);
        return draftResult;
    }
}
