using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Participation;

public sealed class ListAssignedTracks(LearningActor actor, ILearningStore learningStore, TimeProvider timeProvider)
    : IUseCase<AssignedTracksQuery, IReadOnlyList<LearningTrackCard>>
{
    public async Task<Result<IReadOnlyList<LearningTrackCard>>> HandleAsync(AssignedTracksQuery query, CancellationToken cancellationToken)
    {
        var participant = actor.Participant();
        if (!participant.IsSuccess)
        {
            return Result<IReadOnlyList<LearningTrackCard>>.Failure(participant.Error);
        }

        var tracks = await learningStore.ListAssignedTracksAsync(participant.Value.Tenant, participant.Value.Id, cancellationToken);
        return Result<IReadOnlyList<LearningTrackCard>>.Success(
            tracks.Select(track => DayTelling.Told(track, timeProvider)).ToArray());
    }
}
