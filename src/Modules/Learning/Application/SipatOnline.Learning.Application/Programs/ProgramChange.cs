using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>A change to a training: kept together with its audit line (who made it, or the platform itself), or not at all.</summary>
public sealed class ProgramChange(AuditedChange change, AuditLines lines, IProgramTrainings trainings)
{
    /// <summary>A change to a company's training, held meanwhile: two people changing it go one after the other.</summary>
    public Task<Result<T>> OnTrainingAsync<T>(
        string action, ProgramTraining training, Func<CancellationToken, Task<Result<T>>> make, CancellationToken cancellationToken)
        where T : notnull =>
        RunAsync(
            async token =>
            {
                await trainings.HoldAsync(training.Id, token);
                return await make(token);
            },
            new ProgramAct(new TenantId(training.TenantId), action, "sipat_event", training.Id), cancellationToken);

    public Task<Result<T>> RunAsync<T>(Func<CancellationToken, Task<Result<T>>> make, ProgramAct act, CancellationToken cancellationToken)
        where T : notnull =>
        change.RunAsync(make, _ => lines.In(act.Company, act.Action, act.SubjectType, act.SubjectId), cancellationToken);
}
