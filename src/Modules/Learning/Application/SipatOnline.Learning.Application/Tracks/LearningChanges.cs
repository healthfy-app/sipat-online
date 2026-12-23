using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Programs;

namespace SipatOnline.Learning.Application.Tracks;

/// <summary>An administrator's change to a day and its line in the audit, in one transaction.</summary>
public sealed class LearningChanges(LearningActor actor, AuditedChange change, ProgramAccess trainings, TimeProvider timeProvider)
{
    /// <summary>
    /// Why the training a day is of may not change now, or null: the same door as its days (<see cref="ProgramAccess"/>),
    /// so one that ended, in a company with a term, stays as it was.
    /// </summary>
    public async Task<DomainError?> RefuseAsync(Guid sipatEventId, CancellationToken cancellationToken)
    {
        var training = await trainings.FindAsync(sipatEventId, changes: true, cancellationToken);
        return training.IsSuccess ? null : training.Error;
    }

    public Task PersistAsync(string action, string subjectType, Guid subjectId, TenantId tenantId, Action persist, CancellationToken cancellationToken) =>
        PersistAsync(action, subjectType, subjectId, tenantId, () =>
        {
            persist();
            return Task.CompletedTask;
        }, cancellationToken);

    public Task PersistAsync(string action, string subjectType, Guid subjectId, TenantId tenantId, Func<Task> persist, CancellationToken cancellationToken)
    {
        var actorId = actor.AdministratorId;
        return change.RunAsync(
            async _ =>
            {
                await persist();
                return Done.Success;
            },
            _ => new AuditRecord(actorId, tenantId, action, subjectType, subjectId.ToString("D"), timeProvider.GetUtcNow()),
            cancellationToken);
    }
}
