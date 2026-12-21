namespace SipatOnline.BuildingBlocks.Application;

public interface IAuditTrail
{
    /// <summary>
    /// Puts the line in the change being made: it is kept by the next save or commit of the request. Use it before the
    /// store saves, or inside a transaction of the unit of work.
    /// </summary>
    Task WriteAsync(AuditRecord record, CancellationToken cancellationToken);

    /// <summary>
    /// Keeps the line now, for a use case whose store has already saved its change on its own: written after that save,
    /// <see cref="WriteAsync"/> would be left behind with nothing to save it.
    /// </summary>
    Task WriteNowAsync(AuditRecord record, CancellationToken cancellationToken) => WriteAsync(record, cancellationToken);
}
