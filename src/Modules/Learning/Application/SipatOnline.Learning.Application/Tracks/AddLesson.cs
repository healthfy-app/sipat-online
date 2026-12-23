using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Learning.Application.Tracks;

public sealed class AddLesson(LearningActor actor, ITrackStore tracks, LearningChanges changes) : IUseCase<AddLessonCommand, LearningLesson>
{
    public async Task<Result<LearningLesson>> HandleAsync(AddLessonCommand command, CancellationToken cancellationToken)
    {
        var tenant = actor.Administrator();
        if (!tenant.IsSuccess) return tenant.Error;

        if (await tracks.FindAsync(tenant.Value, command.TrackId, cancellationToken) is not { } track) return LearningErrors.TrackNotFound;
        if (await changes.RefuseAsync(track.SipatEventId, cancellationToken) is { } refused) return refused;
        if (await tracks.FindDraftAsync(tenant.Value, command.TrackId, cancellationToken) is not { } revision) return LearningErrors.DraftNotFound;

        var added = revision.AddLesson(command.Title, command.Description, command.ProviderAssetReference, command.DurationMilliseconds);
        if (!added.IsSuccess) return added;

        await changes.PersistAsync("learning.lesson.added", "learning_track", track.Id, tenant.Value,
            () => tracks.SaveRevisionAsync(track, revision, cancellationToken), cancellationToken);
        return added;
    }
}
