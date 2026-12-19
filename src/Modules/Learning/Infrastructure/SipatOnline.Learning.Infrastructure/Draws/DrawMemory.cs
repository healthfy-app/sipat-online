using Microsoft.Extensions.Caching.Memory;
using SipatOnline.Learning.Application.Draws;

namespace SipatOnline.Learning.Infrastructure.Draws;

/// <summary>
/// The short memory of the draw's screen, in the memory of the process. A company watching the same draw asks for the same
/// thing at the same instant: one reading goes to the database and the others wait for it behind a door. The doors are a
/// fixed few, shared by every key, so they never grow with the draws and the people.
/// </summary>
public sealed class DrawMemory(IMemoryCache cache) : IDrawMemory
{
    private static readonly SemaphoreSlim[] Doors = Enumerable.Range(0, 64).Select(_ => new SemaphoreSlim(1, 1)).ToArray();

    public async Task<T?> KeptAsync<T>(string key, Func<T?, int> life, Func<CancellationToken, Task<T?>> read, CancellationToken cancellationToken)
        where T : class
    {
        if (cache.TryGetValue(key, out Kept<T>? kept) && kept is not null) return kept.Value;
        var door = Doors[(key.GetHashCode() & int.MaxValue) % Doors.Length];
        await door.WaitAsync(cancellationToken);
        try
        {
            if (cache.TryGetValue(key, out kept) && kept is not null) return kept.Value;
            var fresh = await read(cancellationToken);
            // what was not found is kept too: asking again for it costs nothing
            cache.Set(key, new Kept<T>(fresh), TimeSpan.FromMilliseconds(life(fresh)));
            return fresh;
        }
        finally
        {
            door.Release();
        }
    }

    private sealed record Kept<T>(T? Value);
}
