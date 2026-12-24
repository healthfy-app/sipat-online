using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Programs;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Learning.Application.Activities;

/// <summary>
/// The games of a day of the participant who asks, in the order of the checks: theirs, of a training that has not ended
/// (when the company has a term), and of a day already open. The games are of a plan: a company that came down from it keeps
/// the days it delivered, without them, and has them back with the plan.
/// </summary>
public sealed class ParticipantActivities(LearningActor actor, IActivityStore store, ITrainingWindow window, IProgramPlan plan, TimeProvider clock)
{
    public Task<Result<ParticipantDay>> FindAsync(Guid trackId, CancellationToken token) => FindAsync(trackId, held: false, token);

    /// <summary>The same, to keep something of a game: the day stays as it was found until the caller's transaction ends.</summary>
    public Task<Result<ParticipantDay>> HoldAsync(Guid trackId, CancellationToken token) => FindAsync(trackId, held: true, token);

    private async Task<Result<ParticipantDay>> FindAsync(Guid trackId, bool held, CancellationToken token)
    {
        var participant = actor.Participant();
        if (!participant.IsSuccess) return participant.Error;
        if (held) await store.HoldDayAsync(trackId, token);
        if (await store.FindAsync(participant.Value, trackId, token) is not { } activities) return ActivityErrors.DayNotFound;
        if (activities.EndsAt is { } endsAt && await window.RefuseFrozenAsync(endsAt, token) is { } ended) return ended;
        if (DayOpening.Refusal(activities.OpensOn, clock) is { } closed) return closed;
        if (activities.Items.Count > 0 && !await plan.HasGamesAsync(token)) activities = activities with { Items = [] };
        return Result<ParticipantDay>.Success(new ParticipantDay(participant.Value, activities));
    }
}
