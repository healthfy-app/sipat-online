using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>Gives up a draw before it is published: it stays in the record as cancelled, and the training can be drawn again.</summary>
public sealed class CancelDraw(DrawAccess access, IDrawStore store) : IUseCase<CancelDrawCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(CancelDrawCommand command, CancellationToken cancellationToken)
    {
        var manager = await access.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<bool>.Failure(manager.Error);
        var found = await access.RunningAsync(manager.Value, command.DrawId, cancellationToken);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        var cancelled = await access.ChangeAsync(
            manager.Value, "cancelled",
            async token => await store.TryEndAsync(found.Value.TenantId, found.Value.Id, DrawStatus.Cancelled, null, token) ? found : DrawErrors.Closed,
            cancellationToken);
        return cancelled.IsSuccess ? Result<bool>.Success(true) : Result<bool>.Failure(cancelled.Error);
    }
}
