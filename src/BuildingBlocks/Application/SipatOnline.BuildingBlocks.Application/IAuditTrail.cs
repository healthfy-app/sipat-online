namespace SipatOnline.BuildingBlocks.Application;

/// <summary>The history of what was done, by whom and when.</summary>
public interface IAuditTrail
{
    /// <summary>
    /// Puts the line in the change being made: it is kept by the next save or commit of the request, and by nothing else. Use
    /// it before the store saves, or inside a transaction of the unit of work (<see cref="AuditedChange"/> does both).
    /// </summary>
    void Queue(AuditRecord record);

    /// <summary>
    /// Keeps the line now, for a use case whose store has already saved its change on its own: a line only queued after that
    /// save (<see cref="Queue"/>) would be left behind with nothing to save it.
    /// </summary>
    Task KeepAsync(AuditRecord record, CancellationToken cancellationToken);
}
