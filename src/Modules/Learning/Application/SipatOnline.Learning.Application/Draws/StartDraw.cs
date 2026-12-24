using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Draws;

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
        var name = DrawNames.Read(command.Name);
        if (!name.IsSuccess) return Result<DrawView>.Failure(name.Error);
        var prizes = DrawPrizes.Read(command.PrizeNames, command.Prizes, command.PrizePhotos);
        if (!prizes.IsSuccess) return Result<DrawView>.Failure(prizes.Error);
        var terms = DrawTerms.Read(command.Mode, command.Rule, command.Chances, command.UnitIds);
        if (!terms.IsSuccess) return Result<DrawView>.Failure(terms.Error);
        if (!manager.Value.Owns(terms.Value.UnitIds)) return Result<DrawView>.Failure(DrawErrors.UnitsOutOfReach);

        var origin = new DrawOrigin(manager.Value.Company.Value, command.SipatEventId, access.Now, access.Who);
        var draw = PrizeDraw.ByHand(origin, terms.Value, prizes.Value, name.Value);
        var started = await access.ChangeAsync(
            manager.Value, "started", token => StartAsync(manager.Value, draw, prizes.Value.Photos, token), cancellationToken);
        return started.IsSuccess
            ? Result<DrawView>.Success(await reading.ViewAsync(draw.TenantId, started.Value, cancellationToken))
            : Result<DrawView>.Failure(started.Error);
    }

    private async Task<Result<PrizeDraw>> StartAsync(DrawManager manager, PrizeDraw draw, IReadOnlyList<DrawPhoto> photos, CancellationToken cancellationToken)
    {
        await store.HoldTrainingAsync(draw.SipatEventId, cancellationToken);
        var existing = await store.ListAsync(draw.TenantId, draw.SipatEventId, cancellationToken);
        // one by hand at a time for the same people; the ones set ahead are apart, and the ones already published stay as they are
        if (existing.Any(other => !other.IsScheduled && other.Status == DrawStatus.Running && other.SharesPeopleWith(draw))) return DrawErrors.AlreadyDrawn;

        var candidates = await urn.CandidatesAsync(manager, draw.SipatEventId, draw.Scope(), cancellationToken);
        if (!candidates.IsSuccess) return candidates.Error;
        draw = draw.WithUrn(candidates.Value);
        if (draw.Entries.Count == 0) return PrizeDrawErrors.EmptyPool;
        await store.AddAsync(draw, photos, cancellationToken);
        return Result<PrizeDraw>.Success(draw);
    }
}
