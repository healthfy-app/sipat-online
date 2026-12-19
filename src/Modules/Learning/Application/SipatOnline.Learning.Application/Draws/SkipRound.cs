using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>A round whose urn has nobody left ends without a winner; one with somebody in it is drawn, never skipped.</summary>
public sealed class SkipRound(DrawAccess access, IDrawStore store, DrawReading reading, TimeProvider clock) : IUseCase<SkipRoundCommand, DrawView>
{
    public async Task<Result<DrawView>> HandleAsync(SkipRoundCommand command, CancellationToken cancellationToken)
    {
        var manager = await access.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<DrawView>.Failure(manager.Error);
        var found = await access.RunningAsync(manager.Value, command.DrawId, cancellationToken);
        if (!found.IsSuccess) return Result<DrawView>.Failure(found.Error);
        var draw = found.Value;
        if (DrawRules.Current(draw) is not { } round || round.Index != command.Round) return Result<DrawView>.Failure(DrawErrors.RoundInvalid);
        if (DrawRules.Urn(draw, round).Count > 0) return Result<DrawView>.Failure(DrawErrors.RoundNotEmpty);
        var pick = new DrawPick(draw.Picks.Count, round.Index, null, DrawPickKind.Skipped, clock.GetUtcNow(), By: access.Who);
        if (!await store.TryAddPickAsync(manager.Value.Company.Value, draw.Id, pick, cancellationToken)) return Result<DrawView>.Failure(DrawErrors.Busy);
        return Result<DrawView>.Success(await reading.ViewAsync(manager.Value.Company.Value, draw with { Picks = [.. draw.Picks, pick] }, cancellationToken));
    }
}
