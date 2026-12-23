using System.Collections.Concurrent;
using Microsoft.Extensions.Options;

namespace SipatOnline.Tenancy.Infrastructure;

/// <summary>
/// Answers every request asks for and that almost never change, each kept for a few seconds. Whoever changes one forgets it
/// on this instance; another instance sees the change after <see cref="TenancyOptions.HostCacheLifetime"/> at most.
/// </summary>
public abstract class AnswerCache<TKey, TAnswer>(TimeProvider clock, IOptions<TenancyOptions> options) where TKey : notnull
{
    private readonly ConcurrentDictionary<TKey, Entry> entries = new();

    public async Task<TAnswer> GetAsync(TKey key, Func<CancellationToken, Task<TAnswer>> load, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        if (entries.TryGetValue(key, out var kept) && kept.ExpiresAt > now) return kept.Answer;

        var answer = await load(cancellationToken);
        if (entries.Count >= options.Value.HostCacheSize) DropExpired(now);
        entries[key] = new Entry(answer, now.Add(options.Value.HostCacheLifetime));
        return answer;
    }

    public void Forget(TKey key) => entries.TryRemove(key, out _);

    private void DropExpired(DateTimeOffset now)
    {
        foreach (var (key, entry) in entries)
        {
            if (entry.ExpiresAt <= now) entries.TryRemove(key, out _);
        }
    }

    private sealed record Entry(TAnswer Answer, DateTimeOffset ExpiresAt);
}
