using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.BuildingBlocks.Application;

/// <summary>
/// The write of a use case in one place: the change, its line in the history and the commit, always in this order and in one
/// transaction. <see cref="IAuditTrail.WriteAsync"/> only queues the line; here the commit that keeps it is explicit, so the
/// use case no longer depends on a store saving after the audit was written. A refused change is not committed: whatever it
/// had saved is undone, and no line is written.
/// </summary>
public sealed class AuditedChange(IApplicationUnitOfWork unitOfWork, IAuditTrail audit)
{
    /// <summary>
    /// Runs <paramref name="change"/> in a transaction; when it succeeds, writes the line <paramref name="record"/> makes of
    /// its result and commits both together.
    /// </summary>
    public async Task<Result<T>> RunAsync<T>(
        Func<CancellationToken, Task<Result<T>>> change,
        Func<T, AuditRecord> record,
        CancellationToken cancellationToken)
        where T : notnull
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var result = await change(cancellationToken);
        if (!result.IsSuccess) return result;

        await audit.WriteAsync(record(result.Value), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}
