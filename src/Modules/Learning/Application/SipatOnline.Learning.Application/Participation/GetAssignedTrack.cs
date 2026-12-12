using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Participation;

public sealed class GetAssignedTrack(LearningActor actor, ILearningStore learningStore, TimeProvider timeProvider)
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
        return experience is null
            ? Result<LearningExperience>.Failure(LearningErrors.AssignedTrackNotFound)
            : Result<LearningExperience>.Success(DayTelling.Told(experience, timeProvider));
    }
}
