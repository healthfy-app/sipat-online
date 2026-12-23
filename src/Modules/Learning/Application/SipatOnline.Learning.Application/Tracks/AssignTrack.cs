using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Assignments;

namespace SipatOnline.Learning.Application.Tracks;

public sealed class AssignTrack(
    LearningActor actor, ITrackStore tracks, ITrackAssignments assignments, LearningChanges changes, TimeProvider timeProvider)
    : IUseCase<AssignTrackCommand, LearningAssignment>
{
    public async Task<Result<LearningAssignment>> HandleAsync(AssignTrackCommand command, CancellationToken cancellationToken)
    {
        var tenant = actor.Administrator();
        if (!tenant.IsSuccess) return tenant.Error;

        var track = await tracks.FindAsync(tenant.Value, command.TrackId, cancellationToken);
        if (track?.CurrentRevisionId is null || await tracks.FindCurrentAsync(tenant.Value, command.TrackId, cancellationToken) is null)
        {
            return LearningErrors.TrackNotPublished;
        }

        if (await changes.RefuseAsync(track.SipatEventId, cancellationToken) is { } refused) return refused;
        if (!await assignments.IsActiveParticipantAsync(tenant.Value, command.ParticipantId, cancellationToken)) return LearningErrors.ParticipantNotFound;
        if (await assignments.IsAssignedAsync(tenant.Value, command.ParticipantId, command.TrackId, cancellationToken)) return LearningErrors.AssignmentExists;

        var assignment = LearningAssignment.Create(tenant.Value, command.TrackId, command.ParticipantId, timeProvider.GetUtcNow());
        if (!assignment.IsSuccess) return assignment;

        await changes.PersistAsync("learning.track.assigned", "learning_assignment", assignment.Value.Id, tenant.Value,
            () => assignments.Add(assignment.Value), cancellationToken);
        return assignment;
    }
}
