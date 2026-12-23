using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>The participant's days; the ones of a training that ended leave the list when the company has a term.</summary>
public sealed class ListAssignedTracks(LearningActor actor, IDeliveredDays days, ILateDays lateDays, ITrainingWindow window,
    TimeProvider timeProvider) : IUseCase<AssignedTracksQuery, IReadOnlyList<LearningTrackCard>>
{
    public async Task<Result<IReadOnlyList<LearningTrackCard>>> HandleAsync(AssignedTracksQuery query, CancellationToken cancellationToken)
    {
        var participant = actor.Participant();
        if (!participant.IsSuccess) return participant.Error;

        var (id, tenant) = participant.Value;
        // someone who became a participant after a training went live (an admin, say) gets its days on the first visit
        await lateDays.GiveAsync(tenant, id, cancellationToken);
        var freeze = await window.FreezeAsync(cancellationToken);
        var delivered = await days.ListAsync(tenant, id, freeze, cancellationToken);
        return Result<IReadOnlyList<LearningTrackCard>>.Success(
            delivered.Select(day => DayTelling.Told(LearningExperience.Of(day).Track, timeProvider)).ToArray());
    }
}
