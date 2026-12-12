using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Tracks;

/// <summary>An administrator's change to a day and its line in the audit, in one transaction.</summary>
public sealed class LearningChanges(
    LearningActor actor,
    IApplicationUnitOfWork unitOfWork,
    IAuditTrail auditTrail,
    TimeProvider timeProvider)
{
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
