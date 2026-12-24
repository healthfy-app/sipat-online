using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>A round whose urn has nobody left ends without a winner; one with somebody in it is drawn, never skipped.</summary>
public sealed class SkipRound(DrawAccess access, DrawReading reading) : IUseCase<SkipRoundCommand, DrawView>
{
    public async Task<Result<DrawView>> HandleAsync(SkipRoundCommand command, CancellationToken cancellationToken)
    {
        var manager = await access.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<DrawView>.Failure(manager.Error);
        var found = await access.RunningAsync(manager.Value, command.DrawId, cancellationToken);
        if (!found.IsSuccess) return Result<DrawView>.Failure(found.Error);
        var draw = found.Value;
        var skipped = await access.KeepAsync(draw, draw.Skip(command.Round, access.Now, access.Who), cancellationToken);
        return skipped.IsSuccess
            ? Result<DrawView>.Success(await reading.ViewAsync(draw.TenantId, skipped.Value, cancellationToken))
            : Result<DrawView>.Failure(skipped.Error);
    }
}
