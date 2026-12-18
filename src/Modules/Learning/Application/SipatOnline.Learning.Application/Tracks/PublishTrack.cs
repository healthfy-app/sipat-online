using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Application.Tracks;

public sealed class PublishTrack(LearningActor actor, ILearningStore learningStore, LearningChanges changes, TimeProvider timeProvider)
    : IUseCase<PublishTrackCommand, LearningTrackRevision>
{
    public async Task<Result<LearningTrackRevision>> HandleAsync(PublishTrackCommand command, CancellationToken cancellationToken)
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

        var revision = await learningStore.FindDraftRevisionAsync(tenant.Value, command.TrackId, cancellationToken);
        if (revision is null)
        {
            return Result<LearningTrackRevision>.Failure(LearningErrors.DraftNotFound);
        }

        var publishResult = revision.Publish(timeProvider.GetUtcNow());
        if (!publishResult.IsSuccess)
        {
            return publishResult;
        }

        var trackResult = track.PublishRevision(revision);
        if (!trackResult.IsSuccess)
        {
            return Result<LearningTrackRevision>.Failure(trackResult.Error);
        }

        await changes.PersistAsync(
            "learning.track.published",
            "learning_track",
            track.Id,
            tenant.Value,
            () => learningStore.SaveRevisionAsync(track, revision, cancellationToken),
            cancellationToken);
        return publishResult;
    }
}
