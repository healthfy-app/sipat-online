using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>
/// The day a participant asks for: theirs, and of a training that has not ended (when the company has a term). One that has
/// not opened yet is given: whoever shows it says so (<see cref="DayTelling"/>).
/// </summary>
public sealed class AssignedTracks(LearningActor actor, ILearningStore learningStore, TrainingWindow window)
{
    public async Task<Result<AssignedTrack>> FindAsync(Guid trackId, CancellationToken cancellationToken)
    {
        var participant = actor.Participant();
        if (!participant.IsSuccess) return participant.Error;

        var (id, tenant) = participant.Value;
        if (await learningStore.GetAssignedExperienceAsync(tenant, id, trackId, cancellationToken) is not { } experience)
            return LearningErrors.AssignedTrackNotFound;
        return experience.Track.SipatEndsAt is { } endsAt && await window.RefuseUseAsync(endsAt, cancellationToken) is { } ended
            ? ended
            : Result<AssignedTrack>.Success(new AssignedTrack(participant.Value, experience));
    }
}
