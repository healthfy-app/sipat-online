using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Application.Tracks;

public sealed class PublishTrack(LearningActor actor, ITrackStore tracks, LearningChanges changes, TimeProvider timeProvider)
    : IUseCase<PublishTrackCommand, LearningTrackRevision>
{
    public async Task<Result<LearningTrackRevision>> HandleAsync(PublishTrackCommand command, CancellationToken cancellationToken)
    {
        var tenant = actor.Administrator();
        if (!tenant.IsSuccess) return tenant.Error;

        if (await tracks.FindAsync(tenant.Value, command.TrackId, cancellationToken) is not { } track) return LearningErrors.TrackNotFound;
        if (await changes.RefuseAsync(track.SipatEventId, cancellationToken) is { } refused) return refused;
        if (await tracks.FindDraftAsync(tenant.Value, command.TrackId, cancellationToken) is not { } revision) return LearningErrors.DraftNotFound;

        var published = revision.Publish(timeProvider.GetUtcNow());
        if (!published.IsSuccess) return published;
        var shown = track.PublishRevision(revision);
        if (!shown.IsSuccess) return shown.Error;

        await changes.PersistAsync("learning.track.published", "learning_track", track.Id, tenant.Value,
            () => tracks.SaveRevisionAsync(track, revision, cancellationToken), cancellationToken);
        return published;
    }
}
