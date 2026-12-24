namespace SipatOnline.Identity.Infrastructure.Security;

/// <summary>
/// The line for hashing a password, which takes a good piece of a processor. When a whole shift signs in, or a whole
/// auditorium signs up, at the same minute, one processor stays free for who is already watching the videos; the others
/// wait here for their turn, holding no thread.
/// </summary>
internal static class PasswordTurns
{
    private static readonly SemaphoreSlim Turns = new(AtOnce);

    /// <summary>How many are hashed at the same time.</summary>
    public static int AtOnce => Math.Max(1, Environment.ProcessorCount - 1);

    public static async Task<T> TakeAsync<T>(Func<Task<T>> hashing, CancellationToken token)
    {
        await Turns.WaitAsync(token);
        try { return await hashing(); }
        finally { Turns.Release(); }
    }
}
