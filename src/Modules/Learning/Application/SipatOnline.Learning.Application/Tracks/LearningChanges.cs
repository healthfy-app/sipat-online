using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Programs;

namespace SipatOnline.Learning.Application.Tracks;

/// <summary>An administrator's change to a day and its line in the audit, in one transaction.</summary>
public sealed class LearningChanges(
    LearningActor actor,
    IApplicationUnitOfWork unitOfWork,
    IAuditTrail auditTrail,
    ProgramAccess trainings,
    TimeProvider timeProvider)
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

    public async Task PersistAsync(
        string action,
        string subjectType,
        Guid subjectId,
        TenantId tenantId,
        Func<Task> persist,
        CancellationToken cancellationToken)
    {
        var actorId = actor.AdministratorId;
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        await persist();
        await auditTrail.WriteAsync(
            new AuditRecord(actorId, tenantId, action, subjectType, subjectId.ToString("D"), timeProvider.GetUtcNow()),
            cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
