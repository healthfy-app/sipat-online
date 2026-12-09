namespace SipatOnline.Identity.Application.Sessions;

/// <summary>Counts attempts per key and window in the database, so every API instance sees the same total: logins, and the refusals of the signup.</summary>
public interface ILoginAttemptCounter
{
    /// <summary>Atomically adds one attempt to the window and returns the new total.</summary>
    Task<int> IncrementAsync(string key, DateTimeOffset windowStart, CancellationToken cancellationToken);

    /// <summary>How many attempts the window has, without adding one.</summary>
    Task<int> CountAsync(string key, DateTimeOffset windowStart, CancellationToken cancellationToken);

    /// <summary>Deletes the windows that started before the cutoff and returns how many were removed.</summary>
    Task<int> PurgeBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken);
}
