using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>A change to a training: kept together with its audit line (who made it, or "system"), or not at all.</summary>
public sealed class ProgramChange(ICurrentActor actor, AuditedChange change, TimeProvider clock)
{
    public Task<Result<Done>> RunAsync(
        Func<CancellationToken, Task<Result<Done>>> make, ProgramAct act, CancellationToken cancellationToken) =>
        change.RunAsync(
            make,
            _ => new AuditRecord(actor.UserId ?? "system", act.Company, act.Action, act.SubjectType, act.SubjectId.ToString("D"), clock.GetUtcNow()),
            cancellationToken);
}
