using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Sipats.Application.Sipats;

/// <summary>Saves a change to a training in one transaction with its record in the audit: both go, or neither does.</summary>
public sealed class SipatEventJournal(IApplicationUnitOfWork unitOfWork, IAuditTrail audit, TimeProvider clock)
{
    /// <param name="persist">What the store does with the training; a refusal from it saves nothing and records nothing.</param>
    public async Task<Result<SipatEvent>> SaveAsync(
        SipatEvent training,
        string actorId,
        string action,
        Func<CancellationToken, Task<Result<bool>>> persist,
        CancellationToken cancellationToken)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var persisted = await persist(cancellationToken);
        if (!persisted.IsSuccess) return Result<SipatEvent>.Failure(persisted.Error);

        await audit.WriteAsync(
            new AuditRecord(actorId, training.TenantId, action, "sipat", training.Id.ToString("D"), clock.GetUtcNow()),
            cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<SipatEvent>.Success(training);
    }
}
