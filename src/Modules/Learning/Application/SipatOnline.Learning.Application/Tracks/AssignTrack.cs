using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Assignments;

namespace SipatOnline.Learning.Application.Tracks;

public sealed class AssignTrack(LearningActor actor, ILearningStore learningStore, LearningChanges changes, TimeProvider timeProvider)
    : IUseCase<AssignTrackCommand, LearningAssignment>
{
    public async Task<Result<LearningAssignment>> HandleAsync(AssignTrackCommand command, CancellationToken cancellationToken)
    {
        var tenant = actor.Administrator();
        if (!tenant.IsSuccess)
        {
            return Result<LearningAssignment>.Failure(tenant.Error);
        }

        var track = await learningStore.FindTrackAsync(tenant.Value, command.TrackId, cancellationToken);
        if (track?.CurrentRevisionId is null ||
            await learningStore.FindCurrentRevisionAsync(tenant.Value, command.TrackId, cancellationToken) is null)
        {
            return Result<LearningAssignment>.Failure(LearningErrors.TrackNotPublished);
        }

        if (await changes.RefuseAsync(track.SipatEventId, cancellationToken) is { } refused)
        {
            return Result<LearningAssignment>.Failure(refused);
        }

        if (!await learningStore.IsActiveParticipantAsync(tenant.Value, command.ParticipantId, cancellationToken))
        {
            return Result<LearningAssignment>.Failure(LearningErrors.ParticipantNotFound);
        }

        if (await learningStore.IsAssignedAsync(tenant.Value, command.ParticipantId, command.TrackId, cancellationToken))
        {
            return Result<LearningAssignment>.Failure(LearningErrors.AssignmentExists);
        }

        var assignment = LearningAssignment.Create(tenant.Value, command.TrackId, command.ParticipantId, timeProvider.GetUtcNow());
        if (!assignment.IsSuccess)
        {
            return assignment;
        }

        await changes.PersistAsync(
            "learning.track.assigned",
            "learning_assignment",
            assignment.Value.Id,
            tenant.Value,
            () => learningStore.AddAssignmentAsync(assignment.Value, cancellationToken),
            cancellationToken);
        return assignment;
    }
}
