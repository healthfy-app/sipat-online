using Npgsql;

namespace SipatOnline.Infrastructure;

/// <summary>The connection string the settings give, with what every connection to the database here has in common.</summary>
internal static class DatabaseConnection
{
    /// <summary>How many statements each connection keeps ready: the ones of the pages people open all day fit in it.</summary>
    private const int ReadyStatements = 120;

    public static string Prepare(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:SipatOnline must be configured with User Secrets or an environment variable.");
        }

        // The same statements run all day: from the fifth time on, the connection keeps each one read and planned.
        // Nothing here changes a session (every lock and setting is of its transaction), so a connection goes back to the
        // pool as it is; resetting it was one more command for each query.
        var builder = new NpgsqlConnectionStringBuilder(connectionString) { NoResetOnClose = true };
        if (builder.MaxAutoPrepare == 0) builder.MaxAutoPrepare = ReadyStatements;
        // PostgreSQL JIT adds ~250 ms to small catalog queries with join plans.
        if (string.IsNullOrWhiteSpace(builder.Options)) builder.Options = "-c jit=off";
        return builder.ConnectionString;
    }
}
