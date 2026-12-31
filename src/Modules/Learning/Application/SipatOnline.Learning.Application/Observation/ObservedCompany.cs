using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Participation;
using SipatOnline.Learning.Domain.Programs;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Learning.Application.Observation;

/// <summary>
/// The company the operation is in, as its participants have it now: the days of every published training, whoever it is for,
/// without the ones that left their lists. Looking changes nothing: no day is given, and nobody's progress comes along.
/// </summary>
public sealed class ObservedCompany(LearningActor actor, IObservedDays days, ITrainingWindow window, TimeProvider timeProvider)
{
    public async Task<Result<IReadOnlyList<DeliveredDay>>> DaysAsync(CancellationToken cancellationToken)
    {
        var company = actor.ObservedCompany();
        if (!company.IsSuccess) return company.Error;

        var freeze = await window.ParticipantsFreezeAsync(cancellationToken);
        return Result<IReadOnlyList<DeliveredDay>>.Success(await days.ListAsync(company.Value, freeze, cancellationToken));
    }

    /// <summary>One that has not opened yet is given: whoever shows it says so.</summary>
    public async Task<Result<DeliveredDay>> DayAsync(Guid trackId, CancellationToken cancellationToken)
    {
        var company = actor.ObservedCompany();
        if (!company.IsSuccess) return company.Error;

        var freeze = await window.ParticipantsFreezeAsync(cancellationToken);
        return await days.FindAsync(company.Value, trackId, freeze, cancellationToken) is { } day
            ? Result<DeliveredDay>.Success(day)
            : ObservationErrors.DayNotFound;
    }

    /// <summary>The same, for what is inside of it: closed until it opens, as it is for the participants.</summary>
    public async Task<Result<DeliveredDay>> OpenDayAsync(Guid trackId, CancellationToken cancellationToken)
    {
        var found = await DayAsync(trackId, cancellationToken);
        return found.IsSuccess && DayOpening.Refusal(found.Value.Place.OpensOn, timeProvider) is { } closed ? closed : found;
    }
}
