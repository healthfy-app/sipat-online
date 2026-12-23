using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application;

/// <summary>
/// The operation, at its own address: whether it is who asks, and what it does, kept with its line in the history, both or
/// neither. Each use case still says how it refuses whoever is not the operation.
/// </summary>
public sealed class OperationDesk(ICurrentActor actor, ITenantContext tenantContext, AuditedChange audited, AuditLines lines)
{
    public bool IsAsking => PlatformOperation.IsAsking(actor, tenantContext);

    /// <summary>Who asks, for what goes on in their name: a company that follows its order, a renewal undone.</summary>
    public string Actor => actor.UserId ?? AuditActors.System;

    /// <summary>A change and its line, in one transaction. A refused change is undone and leaves no line.</summary>
    public Task<Result<T>> KeepAsync<T>(Func<CancellationToken, Task<Result<T>>> change, Func<AuditLines, T, AuditRecord> line,
        CancellationToken cancellationToken)
        where T : notnull =>
        audited.RunAsync(change, kept => line(lines, kept), cancellationToken);

    /// <summary>The same for a change of many things at once, or one that may find everything as asked: a line for each that did change.</summary>
    public Task<Result<T>> KeepAsync<T>(Func<CancellationToken, Task<Result<T>>> change, Func<AuditLines, T, IReadOnlyList<AuditRecord>> records,
        CancellationToken cancellationToken)
        where T : notnull =>
        audited.RunAsync(change, kept => records(lines, kept), cancellationToken);

    /// <summary>The same for a change nothing can refuse.</summary>
    public Task<Result<Done>> KeepAsync(Func<CancellationToken, Task> change, Func<AuditLines, AuditRecord> line, CancellationToken cancellationToken) =>
        audited.RunAsync(
            async token =>
            {
                await change(token);
                return Done.Success;
            },
            _ => line(lines), cancellationToken);
}
