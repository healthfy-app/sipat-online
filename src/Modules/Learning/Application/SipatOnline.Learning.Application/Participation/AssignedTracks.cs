using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>
/// The day a participant asks for: theirs, and of a training that has not ended (when the company has a term). One that has
/// not opened yet is given: whoever shows it says so (<see cref="DayTelling"/>).
/// </summary>
public sealed class AssignedTracks(LearningActor actor, IDeliveredDays days, TrainingWindow window)
{
    public async Task<Result<AssignedTrack>> FindAsync(Guid trackId, CancellationToken cancellationToken)
    {
        var participant = actor.Participant();
        if (!participant.IsSuccess) return participant.Error;

        var (id, tenant) = participant.Value;
        if (await days.FindAsync(tenant, id, trackId, cancellationToken) is not { } day) return LearningErrors.AssignedTrackNotFound;
        return day.Training is { } training && await window.RefuseUseAsync(training.EndsAt, cancellationToken) is { } ended
            ? ended
            : Result<AssignedTrack>.Success(new AssignedTrack(participant.Value, LearningExperience.Of(day)));
    }
}
