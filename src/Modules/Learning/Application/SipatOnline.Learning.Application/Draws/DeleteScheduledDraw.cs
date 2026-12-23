using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>Takes a draw set ahead out of its training while it waits; one already drawn stays, with its record.</summary>
public sealed class DeleteScheduledDraw(DrawAccess access, ProgramAccess programs, IScheduledDrawStore store) : IUseCase<DeleteScheduledDrawCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(DeleteScheduledDrawCommand command, CancellationToken cancellationToken)
    {
        var manager = await access.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<bool>.Failure(manager.Error);
        var draw = await access.DrawAsync(manager.Value, command.DrawId, cancellationToken);
        if (!draw.IsSuccess) return Result<bool>.Failure(draw.Error);
        if (draw.Value.Status != DrawStatus.Scheduled) return Result<bool>.Failure(DrawErrors.ScheduleDrawn);
        var training = await programs.FindAsync(draw.Value.SipatEventId, changes: true, cancellationToken);
        if (!training.IsSuccess) return Result<bool>.Failure(training.Error);
        var deleted = await access.ChangeAsync(
            manager.Value, "unscheduled",
            async token => await store.DeleteScheduledAsync(draw.Value.TenantId, draw.Value.Id, token) ? draw : DrawErrors.ScheduleDrawn,
            cancellationToken);
        return deleted.IsSuccess ? Result<bool>.Success(true) : Result<bool>.Failure(deleted.Error);
    }
}
