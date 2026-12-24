using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws.Scheduling;

/// <summary>Takes a draw set ahead out of its training while it waits; one already drawn stays, with its record.</summary>
public sealed class DeleteScheduledDraw(DrawAccess access, ProgramAccess programs, IScheduledDrawStore store) : IUseCase<DeleteScheduledDrawCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(DeleteScheduledDrawCommand command, CancellationToken cancellationToken)
    {
        var manager = await access.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return manager.Error;
        var draw = await access.DrawAsync(manager.Value, command.DrawId, cancellationToken);
        if (!draw.IsSuccess) return draw.Error;
        if (draw.Value.Status != DrawStatus.Scheduled) return DrawErrors.ScheduleDrawn;
        var training = await programs.FindAsync(draw.Value.SipatEventId, changes: true, cancellationToken);
        if (!training.IsSuccess) return training.Error;
        var deleted = await access.ChangeAsync(
            manager.Value, "unscheduled",
            async token => await store.DeleteScheduledAsync(draw.Value.TenantId, draw.Value.Id, token) ? draw : DrawErrors.ScheduleDrawn,
            cancellationToken);
        return deleted.AsDone();
    }
}
