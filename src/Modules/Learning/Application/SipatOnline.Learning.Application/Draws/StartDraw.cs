using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// Starts a draw: the urn is fixed now, with who the rule puts in it and their chances, so the record shows who could win.
/// A training has as many draws as wanted, one after the other: another one for the same units is refused only while one
/// made by hand still runs.
/// </summary>
public sealed class StartDraw(DrawAccess access, DrawUrn urn, IDrawStore store, DrawReading reading) : IUseCase<StartDrawCommand, DrawView>
{
    public async Task<Result<DrawView>> HandleAsync(StartDrawCommand command, CancellationToken cancellationToken)
    {
        var manager = await access.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<DrawView>.Failure(manager.Error);
        var called = DrawRules.Name(command.Name);
        if (called.Length > DrawRules.MaxScheduledName) return Result<DrawView>.Failure(DrawErrors.ScheduleNameInvalid);
        var prizes = DrawPrizes.Read(command.PrizeNames, command.Prizes, command.PrizePhotos);
        if (!prizes.IsSuccess) return Result<DrawView>.Failure(prizes.Error);

        var units = (command.UnitIds ?? []).Distinct().ToArray();
        if (command.Mode == DrawMode.Unit && units.Length == 0) return Result<DrawView>.Failure(DrawErrors.UnitsRequired);
        if (!manager.Value.Owns(units)) return Result<DrawView>.Failure(DrawErrors.UnitsOutOfReach);

        var tenantId = manager.Value.Company.Value;
        var draw = new PrizeDraw(Guid.NewGuid(), tenantId, command.SipatEventId, command.Mode, command.Rule, command.Chances, prizes.Value.Count, units,
            DrawStatus.Running, access.Now, access.Who, null, [], [], prizes.Value.Names, string.Empty, prizes.Value.Photos.Select(photo => photo.Prize).ToArray(),
            called.Length == 0 ? null : called);
        var started = await access.ChangeAsync(
            manager.Value, "started", token => StartAsync(manager.Value, draw, prizes.Value.Photos, token), cancellationToken);
        return started.IsSuccess
            ? Result<DrawView>.Success(await reading.ViewAsync(tenantId, started.Value, cancellationToken))
            : Result<DrawView>.Failure(started.Error);
    }

    private async Task<Result<PrizeDraw>> StartAsync(DrawManager manager, PrizeDraw draw, IReadOnlyList<DrawPhoto> photos, CancellationToken cancellationToken)
    {
        await store.HoldTrainingAsync(draw.SipatEventId, cancellationToken);
        var existing = await store.ListAsync(draw.TenantId, draw.SipatEventId, cancellationToken);
        // one by hand at a time for the same people; the ones set ahead are apart, and the ones already published stay as they are
        if (existing.Any(other => !other.IsScheduled && other.Status == DrawStatus.Running && SharesPeople(other, draw))) return DrawErrors.AlreadyDrawn;

        var scope = draw.UnitIds.Count == 0 ? PeopleScope.Everyone : PeopleScope.Of(draw.UnitIds);
        var candidates = await urn.CandidatesAsync(manager, draw.SipatEventId, scope, cancellationToken);
        if (!candidates.IsSuccess) return candidates.Error;
        var entries = DrawRules.Entries(candidates.Value, draw.Rule, draw.Chances);
        if (entries.Count == 0) return DrawErrors.EmptyPool;

        draw = draw with { Entries = entries, UrnCode = DrawRules.UrnCode(entries) };
        await store.AddAsync(draw, photos, cancellationToken);
        return Result<PrizeDraw>.Success(draw);
    }

    private static bool SharesPeople(PrizeDraw one, PrizeDraw other) =>
        one.UnitIds.Count == 0 || other.UnitIds.Count == 0 || one.UnitIds.Intersect(other.UnitIds).Any();
}
