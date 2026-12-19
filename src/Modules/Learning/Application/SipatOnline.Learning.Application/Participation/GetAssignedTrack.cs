using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>A day of the participant, with its videos; one of a training that ended is refused when the company has a term.</summary>
public sealed class GetAssignedTrack(LearningActor actor, ILearningStore learningStore, TrainingWindow window, TimeProvider timeProvider)
    : IUseCase<AssignedTrackQuery, LearningExperience>
{
    public async Task<Result<LearningExperience>> HandleAsync(AssignedTrackQuery query, CancellationToken cancellationToken)
    {
        var participant = actor.Participant();
        if (!participant.IsSuccess)
        {
            return Result<LearningExperience>.Failure(participant.Error);
        }

        var experience = await learningStore.GetAssignedExperienceAsync(
            participant.Value.Tenant, participant.Value.Id, query.TrackId, cancellationToken);
        if (experience is null)
        {
            return Result<LearningExperience>.Failure(LearningErrors.AssignedTrackNotFound);
        }

        return experience.Track.SipatEndsAt is { } endsAt && await window.RefuseUseAsync(endsAt, cancellationToken) is { } ended
            ? Result<LearningExperience>.Failure(ended)
            : Result<LearningExperience>.Success(DayTelling.Told(experience, timeProvider));
    }
}
