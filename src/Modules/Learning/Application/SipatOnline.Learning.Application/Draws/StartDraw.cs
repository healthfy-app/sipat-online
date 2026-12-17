using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// Starts a draw: the urn is fixed now, with who the rule puts in it and their chances, so the record shows who could win.
/// A training has one draw per unit: another one, while it runs or after it was published, is refused.
/// </summary>
public sealed class StartDraw(DrawAccess access, DrawUrn urn, IDrawStore store, DrawReading reading, TimeProvider clock)
    : IUseCase<StartDrawCommand, DrawView>
{
    public async Task<Result<DrawView>> HandleAsync(StartDrawCommand command, CancellationToken cancellationToken)
    {
        var manager = await access.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<DrawView>.Failure(manager.Error);
        if (command.Prizes is < 1 or > DrawRules.MaxPrizes) return Result<DrawView>.Failure(DrawErrors.PrizesInvalid);
        var units = (command.UnitIds ?? []).Distinct().ToArray();
        if (command.Mode == DrawMode.Unit && units.Length == 0) return Result<DrawView>.Failure(DrawErrors.UnitsRequired);
        if (!manager.Value.Owns(units)) return Result<DrawView>.Failure(DrawErrors.UnitsOutOfReach);

        var tenantId = manager.Value.Company.Value;
        var existing = await store.ListAsync(tenantId, command.SipatEventId, cancellationToken);
        if (existing.Any(draw => draw.Status != DrawStatus.Cancelled && (draw.UnitIds.Count == 0 || units.Length == 0 || draw.UnitIds.Intersect(units).Any())))
        {
            return Result<DrawView>.Failure(DrawErrors.AlreadyDrawn);
        }

        var candidates = await urn.CandidatesAsync(manager.Value, command.SipatEventId, units.Length == 0 ? PeopleScope.Everyone : PeopleScope.Of(units),
            cancellationToken);
        if (!candidates.IsSuccess) return Result<DrawView>.Failure(candidates.Error);
        var entries = candidates.Value
            .Where(candidate => DrawRules.Eligible(candidate.DaysDone, candidate.DaysTotal, command.Rule))
            .Select(candidate => new DrawEntry(candidate.Person.PersonId, candidate.Person.UnitId, candidate.DaysDone,
                DrawRules.Weight(candidate.DaysDone, command.Chances)))
            .ToArray();
        if (entries.Length == 0) return Result<DrawView>.Failure(DrawErrors.EmptyPool);

        var draw = new PrizeDraw(Guid.NewGuid(), tenantId, command.SipatEventId, command.Mode, command.Rule, command.Chances, command.Prizes, units,
            DrawStatus.Running, clock.GetUtcNow(), access.Who, null, entries, []);
        await store.AddAsync(draw, cancellationToken);
        return Result<DrawView>.Success(await reading.ViewAsync(tenantId, draw, cancellationToken));
    }
}
