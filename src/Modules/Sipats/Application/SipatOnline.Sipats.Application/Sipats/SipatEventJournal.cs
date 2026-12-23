using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Application.Sipats;

/// <summary>Saves a change to a training in one transaction with its record in the audit: both go, or neither does.</summary>
public sealed class SipatEventJournal(AuditedChange change, TimeProvider clock)
{
    /// <param name="make">What is done, and to which training; a refusal from it saves nothing and records nothing.</param>
    public Task<Result<SipatEvent>> SaveAsync(
        string actorId, string action, Func<CancellationToken, Task<Result<SipatEvent>>> make, CancellationToken cancellationToken) =>
        change.RunAsync(make,
            training => new AuditRecord(actorId, training.TenantId, action, "sipat", training.Id.ToString("D"), clock.GetUtcNow()),
            cancellationToken);
}
