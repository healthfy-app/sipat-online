using SipatOnline.Learning.Application;

namespace SipatOnline.Learning.Infrastructure.Ranking;

/// <summary>
/// What the ranking and the numbers of the games add up is kept for a few seconds: everyone opens the ranking in the same
/// week, and when thousands ask together one adds it up and the rest wait for it.
/// </summary>
public sealed class RankingMemory(IShortMemory memory, RankingMemoryOptions options)
{
    private readonly int life = (int)options.Kept.TotalMilliseconds;

    public async Task<T> KeptAsync<T>(string key, Func<CancellationToken, Task<T>> read, CancellationToken cancellationToken) where T : class =>
        (await memory.KeptAsync<T>(key, _ => life, async token => await read(token), cancellationToken))!;
}
