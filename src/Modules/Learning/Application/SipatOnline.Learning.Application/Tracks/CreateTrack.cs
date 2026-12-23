using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Application.Tracks;

public sealed class CreateTrack(LearningActor actor, ITrackStore tracks, LearningChanges changes, TimeProvider timeProvider)
    : IUseCase<CreateTrackCommand, LearningTrack>
{
    public async Task<Result<LearningTrack>> HandleAsync(CreateTrackCommand command, CancellationToken cancellationToken)
    {
        var tenant = actor.Administrator();
        if (!tenant.IsSuccess) return tenant.Error;

        if (!await tracks.TrainingExistsAsync(tenant.Value, command.SipatEventId, cancellationToken)) return LearningErrors.SipatNotFound;
        if (await changes.RefuseAsync(command.SipatEventId, cancellationToken) is { } refused) return refused;

        var track = LearningTrack.Create(tenant.Value, command.SipatEventId, command.Title, command.Description, timeProvider.GetUtcNow());
        if (!track.IsSuccess) return track;
        var revision = LearningTrackRevision.CreateDraft(track.Value.Id, tenant.Value, 1, timeProvider.GetUtcNow());
        if (!revision.IsSuccess) return revision.Error;

        await changes.PersistAsync("learning.track.created", "learning_track", track.Value.Id, tenant.Value,
            () => tracks.Add(track.Value, revision.Value), cancellationToken);
        return track;
    }
}
