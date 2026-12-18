using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>The participant's days; the ones of a training that ended leave the list when the company has a term.</summary>
public sealed class ListAssignedTracks(LearningActor actor, ILearningStore learningStore, TrainingWindow window, TimeProvider timeProvider)
    : IUseCase<AssignedTracksQuery, IReadOnlyList<LearningTrackCard>>
{
    public async Task<Result<IReadOnlyList<LearningTrackCard>>> HandleAsync(AssignedTracksQuery query, CancellationToken cancellationToken)
    {
        var participant = actor.Participant();
        if (!participant.IsSuccess)
        {
            return Result<IReadOnlyList<LearningTrackCard>>.Failure(participant.Error);
        }

        var freeze = await window.FreezeAsync(cancellationToken);
        var tracks = await learningStore.ListAssignedTracksAsync(participant.Value.Tenant, participant.Value.Id, freeze, cancellationToken);
        return Result<IReadOnlyList<LearningTrackCard>>.Success(
            tracks.Select(track => DayTelling.Told(track, timeProvider)).ToArray());
    }
}
