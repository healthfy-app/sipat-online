using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Learning.Application.Participation;

/// <summary>
/// The day a participant asks for: theirs, and of a training that has not ended (when the company has a term). One that has
/// not opened yet is given: whoever shows it says so (<see cref="DayTelling"/>).
/// </summary>
public sealed class AssignedTracks(LearningActor actor, IDeliveredDays days, ITrainingWindow window)
{
    /// <summary>The day whole, with its videos and what was watched of each.</summary>
    public async Task<Result<LearningExperience>> FindAsync(Guid trackId, CancellationToken cancellationToken)
    {
        var participant = actor.Participant();
        if (!participant.IsSuccess) return participant.Error;

        var (id, tenant) = participant.Value;
        if (await days.FindAsync(tenant, id, trackId, cancellationToken) is not { } day) return LearningErrors.AssignedTrackNotFound;
        return await EndedAsync(day.Training?.EndsAt, cancellationToken) is { } ended
            ? ended
            : Result<LearningExperience>.Success(LearningExperience.Of(day));
    }

    /// <summary>The same answer for who only needs to know whether the day opens to them, as a picture of it: in one light query.</summary>
    public async Task<Result<AssignedDay>> CheckAsync(Guid trackId, CancellationToken cancellationToken)
    {
        var participant = actor.Participant();
        if (!participant.IsSuccess) return participant.Error;

        var (id, tenant) = participant.Value;
        if (await days.FindTrainingAsync(tenant, id, trackId, cancellationToken) is not { } training) return LearningErrors.AssignedTrackNotFound;
        return await EndedAsync(training.EndsAt, cancellationToken) is { } ended
            ? ended
            : Result<AssignedDay>.Success(new AssignedDay(tenant, training.SipatEventId));
    }

    private async Task<DomainError?> EndedAsync(DateTimeOffset? endsAt, CancellationToken cancellationToken) =>
        endsAt is { } end ? await window.RefuseFrozenAsync(end, cancellationToken) : null;
}
