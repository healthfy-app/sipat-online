using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>
/// A change to a company's training: kept together with its line in the history (who made it, or the platform itself), or not
/// at all. The training is held meanwhile: two people changing it go one after the other.
/// </summary>
public sealed class ProgramChange(AuditedChange change, AuditLines lines, IProgramTrainings trainings)
{
    /// <param name="act">What the history says of what was made; null when everything already was as asked, and it says nothing.</param>
    public Task<Result<T>> OnTrainingAsync<T>(
        ProgramTraining training, Func<CancellationToken, Task<Result<T>>> make, Func<T, ProgramAct?> act, CancellationToken cancellationToken)
        where T : notnull =>
        change.RunAsync(
            async token =>
            {
                await trainings.HoldAsync(training.Id, token);
                return await make(token);
            },
            made => act(made) is { } said
                ? [lines.In(new TenantId(training.TenantId), said.Action, "sipat_event", training.Id, said.Detail)]
                : [],
            cancellationToken);
}
