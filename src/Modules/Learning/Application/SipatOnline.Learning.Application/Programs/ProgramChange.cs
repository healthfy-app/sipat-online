using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>A change to a training: kept together with its audit line (who made it, or the platform itself), or not at all.</summary>
public sealed class ProgramChange(ICurrentActor actor, AuditedChange change, IProgramTrainings trainings, TimeProvider clock)
{
    /// <summary>A change to a company's training, held meanwhile: two people changing it go one after the other.</summary>
    public Task<Result<Done>> OnTrainingAsync(
        string action, ProgramTraining training, Func<CancellationToken, Task<Result<Done>>> make, CancellationToken cancellationToken) =>
        RunAsync(
            async token =>
            {
                await trainings.HoldAsync(training.Id, token);
                return await make(token);
            },
            new ProgramAct(new TenantId(training.TenantId), action, "sipat_event", training.Id), cancellationToken);

    public Task<Result<Done>> RunAsync(
        Func<CancellationToken, Task<Result<Done>>> make, ProgramAct act, CancellationToken cancellationToken) =>
        change.RunAsync(
            make,
            _ => new AuditRecord(actor.UserId ?? AuditActors.System, act.Company, act.Action, act.SubjectType, act.SubjectId.ToString("D"), clock.GetUtcNow()),
            cancellationToken);
}
