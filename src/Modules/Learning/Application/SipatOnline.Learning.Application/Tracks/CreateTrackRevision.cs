using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Application.Tracks;

public sealed class CreateTrackRevision(LearningActor actor, ITrackStore tracks, LearningChanges changes, TimeProvider timeProvider)
    : IUseCase<CreateTrackRevisionCommand, LearningTrackRevision>
{
    public async Task<Result<LearningTrackRevision>> HandleAsync(CreateTrackRevisionCommand command, CancellationToken cancellationToken)
    {
        var tenant = actor.Administrator();
        if (!tenant.IsSuccess) return tenant.Error;

        if (await tracks.FindAsync(tenant.Value, command.TrackId, cancellationToken) is not { } track) return LearningErrors.TrackNotFound;
        if (await changes.RefuseAsync(track.SipatEventId, cancellationToken) is { } refused) return refused;
        if (await tracks.FindCurrentAsync(tenant.Value, command.TrackId, cancellationToken) is not { } current)
        {
            return LearningErrors.PublishedRevisionNotFound;
        }

        if (await tracks.FindDraftAsync(tenant.Value, command.TrackId, cancellationToken) is not null) return LearningErrors.DraftExists;

        var draft = current.CreateNextDraft(timeProvider.GetUtcNow());
        if (!draft.IsSuccess) return draft;

        await changes.PersistAsync("learning.track.revision_created", "learning_track", command.TrackId, tenant.Value,
            () => tracks.AddRevision(draft.Value), cancellationToken);
        return draft;
    }
}
