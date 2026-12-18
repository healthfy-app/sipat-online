using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Programs;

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
        if (!await store.DeleteScheduledAsync(manager.Value.Company.Value, draw.Value.Id, cancellationToken)) return Result<bool>.Failure(DrawErrors.ScheduleDrawn);
        await access.AuditAsync(manager.Value, draw.Value.Id, "unscheduled", cancellationToken);
        return Result<bool>.Success(true);
    }
}
