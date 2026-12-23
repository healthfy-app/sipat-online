using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Learning.Application.Activities;

/// <summary>
/// The games of a day of the participant who asks, in the order of the checks: theirs, of a training that has not ended
/// (when the company has a term), and of a day already open.
/// </summary>
public sealed class ParticipantActivities(LearningActor actor, IActivityStore store, ITrainingWindow window, TimeProvider clock)
{
    public async Task<Result<ParticipantDay>> FindAsync(Guid trackId, CancellationToken token)
    {
        var participant = actor.Participant();
        if (!participant.IsSuccess) return participant.Error;
        if (await store.FindAsync(participant.Value, trackId, token) is not { } activities) return ActivityErrors.DayNotFound;
        if (activities.EndsAt is { } endsAt && await window.RefuseFrozenAsync(endsAt, token) is { } ended) return ended;
        if (DayOpening.Refusal(activities.OpensOn, clock) is { } closed) return closed;
        return Result<ParticipantDay>.Success(new ParticipantDay(participant.Value, activities));
    }
}
