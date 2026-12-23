using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.BuildingBlocks.Application;

/// <summary>
/// The write of a use case in one place: the change, its lines in the history and the commit, always in this order and in one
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
    public Task<Result<T>> RunAsync<T>(
        Func<CancellationToken, Task<Result<T>>> change,
        Func<T, AuditRecord> record,
        CancellationToken cancellationToken)
        where T : notnull =>
        RunAsync(change, result => [record(result)], cancellationToken);

    /// <summary>
    /// The same, for a change of many things at once: a line for each one that did change, and none when the change found
    /// everything as it should be.
    /// </summary>
    public async Task<Result<T>> RunAsync<T>(
        Func<CancellationToken, Task<Result<T>>> change,
        Func<T, IReadOnlyList<AuditRecord>> records,
        CancellationToken cancellationToken)
        where T : notnull
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        var result = await change(cancellationToken);
        if (!result.IsSuccess) return result;

        foreach (var record in records(result.Value)) await audit.WriteAsync(record, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}
