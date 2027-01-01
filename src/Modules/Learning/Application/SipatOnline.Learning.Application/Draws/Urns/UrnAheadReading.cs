using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Draws.Scheduling;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws.Urns;

/// <summary>
/// Reads the urn of a draw that is only being chosen: on a day of the training, it counts the days up to that one. A
/// training not published yet has nobody in it, and has its days.
/// </summary>
public sealed class UrnAheadReading(DrawAccess access, ProgramAccess programs, DrawUrn urn, DrawSchedule schedule)
{
    public async Task<Result<UrnAhead>> ReadAsync(Guid sipatEventId, Guid? dayId, PeopleScope scope, CancellationToken cancellationToken)
    {
        var manager = await access.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return manager.Error;
        // a training within reach is one a draw can be set in, published or not
        var within = await programs.FindAsync(sipatEventId, changes: false, cancellationToken) is { IsSuccess: true };
        if (dayId is not null && !within) return DrawErrors.TrainingNotFound;
        IReadOnlyDictionary<Guid, DrawDay> days = within ? await schedule.DaysAsync(sipatEventId, cancellationToken) : new Dictionary<Guid, DrawDay>();
        int? upToDay = dayId is { } heldOn && days.TryGetValue(heldOn, out var day) ? day.Number : null;
        var candidates = await urn.CandidatesAsync(manager.Value, sipatEventId, scope, cancellationToken, upToDay);
        if (!candidates.IsSuccess && (!within || candidates.Error != DrawErrors.TrainingNotFound)) return candidates.Error;
        return Result<UrnAhead>.Success(new UrnAhead(manager.Value, candidates.IsSuccess ? candidates.Value : [], [.. days.Values.OrderBy(item => item.Number)]));
    }
}
