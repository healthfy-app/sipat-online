using Npgsql;

namespace SipatOnline.Infrastructure.Persistence;

/// <summary>Another transaction got in the way of this one, and it is to be tried again from the start.</summary>
public static class TransactionConflicts
{
    /// <summary>
    /// Whether it failed for that. The database says it of any command: one sent on its own fails with the database's error, a
    /// query or a save with one of Entity Framework's that has it inside.
    /// </summary>
    public static bool IsTransactionConflict(this Exception exception) =>
        exception is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected } ||
        exception.InnerException is { } inner && inner.IsTransactionConflict();
}
