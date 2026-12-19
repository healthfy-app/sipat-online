using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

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
        await store.SetStatusAsync(manager.Value.Company.Value, found.Value.Id, DrawStatus.Cancelled, null, cancellationToken);
        await access.AuditAsync(manager.Value, found.Value.Id, "cancelled", cancellationToken);
        return Result<bool>.Success(true);
    }
}
