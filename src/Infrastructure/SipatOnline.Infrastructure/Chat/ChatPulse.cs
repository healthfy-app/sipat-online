using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;

namespace SipatOnline.Infrastructure.Chat;

/// <summary>
/// What the chat keeps in memory so that asking "anything new?" costs almost nothing: the last message of each group
/// (kept for a few seconds), how fast each person is writing, and the blocked words. One per API instance.
/// </summary>
public sealed class ChatPulse(TimeProvider clock)
{
    public const int MessagesPerMinute = 12;
    private static readonly TimeSpan LastKept = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan WordsKept = TimeSpan.FromSeconds(30);

    private readonly ConcurrentDictionary<(Guid Tenant, Guid Group), (long Id, DateTimeOffset At)> last = new();
    private readonly ConcurrentDictionary<Guid, Queue<DateTimeOffset>> writes = new();
    private (IReadOnlyCollection<string> Keys, DateTimeOffset At)? words;

    public long? Last(Guid tenant, Guid group) =>
        last.TryGetValue((tenant, group), out var kept) && clock.GetUtcNow() - kept.At < LastKept ? kept.Id : null;

    public void Keep(Guid tenant, Guid group, long id) => last[(tenant, group)] = (id, clock.GetUtcNow());

    /// <summary>A message was just written: the group's last one is known without asking the database.</summary>
    public void Wrote(Guid tenant, Guid group, long id) =>
        last.AddOrUpdate((tenant, group), (id, clock.GetUtcNow()), (_, kept) => (Math.Max(kept.Id, id), clock.GetUtcNow()));

    /// <summary>False when the person already wrote <see cref="MessagesPerMinute"/> messages in the last minute.</summary>
    public bool MayWrite(Guid user)
    {
        var now = clock.GetUtcNow();
        var recent = writes.GetOrAdd(user, _ => new Queue<DateTimeOffset>());
        lock (recent)
        {
            while (recent.Count > 0 && now - recent.Peek() > TimeSpan.FromMinutes(1)) recent.Dequeue();
            if (recent.Count >= MessagesPerMinute) return false;
            recent.Enqueue(now);
            return true;
        }
    }

    public IReadOnlyCollection<string>? Words() => words is { } kept && clock.GetUtcNow() - kept.At < WordsKept ? kept.Keys : null;

    public void KeepWords(IReadOnlyCollection<string> keys) => words = (keys, clock.GetUtcNow());

    public void ForgetWords() => words = null;

    /// <summary>The blocked words as they are compared, read again only when the ones in memory are old.</summary>
    public async Task<IReadOnlyCollection<string>> WordsAsync(PlatformDbContext db, CancellationToken token)
    {
        if (Words() is { } kept) return kept;
        var keys = await db.ChatBlockedWords.AsNoTracking().Select(item => item.WordKey).ToArrayAsync(token);
        KeepWords(keys);
        return keys;
    }
}
