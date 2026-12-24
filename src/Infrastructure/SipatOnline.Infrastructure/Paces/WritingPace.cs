using System.Collections.Concurrent;
using Microsoft.Extensions.Options;

namespace SipatOnline.Infrastructure.Paces;

/// <summary>
/// How fast each person puts something before the others: one budget for the chat, the comments, the help and the changes
/// of picture and character, kept in memory. One per API instance. Who stopped writing is forgotten, so the memory holds
/// the people who write now and not everyone who ever wrote.
/// </summary>
public sealed class WritingPace(IOptions<WritingPaceOptions> options, TimeProvider clock)
{
    private readonly ConcurrentDictionary<Guid, Queue<DateTimeOffset>> writes = new();
    private long cleanedAt;

    /// <summary>How many people are in the memory now.</summary>
    public int Remembered => writes.Count;

    /// <summary>False when the person already wrote all that the window takes.</summary>
    public bool MayWrite(Guid user)
    {
        var limits = options.Value;
        var now = clock.GetUtcNow();
        ForgetWhoStopped(now, limits.Window);
        while (true)
        {
            var recent = writes.GetOrAdd(user, _ => new Queue<DateTimeOffset>());
            lock (recent)
            {
                // forgotten between the two lines: nobody would count what is written in it
                if (!writes.TryGetValue(user, out var kept) || kept != recent) continue;
                DropOld(recent, now, limits.Window);
                if (recent.Count >= limits.Writes) return false;
                recent.Enqueue(now);
                return true;
            }
        }
    }

    /// <summary>Once in a window, by whoever is the first to write in it; the others go on without waiting.</summary>
    private void ForgetWhoStopped(DateTimeOffset now, TimeSpan window)
    {
        var last = Interlocked.Read(ref cleanedAt);
        if (now.UtcTicks - last <= window.Ticks || Interlocked.CompareExchange(ref cleanedAt, now.UtcTicks, last) != last) return;
        foreach (var person in writes)
        {
            lock (person.Value)
            {
                DropOld(person.Value, now, window);
                if (person.Value.Count == 0) writes.TryRemove(person);
            }
        }
    }

    private static void DropOld(Queue<DateTimeOffset> recent, DateTimeOffset now, TimeSpan window)
    {
        while (recent.Count > 0 && now - recent.Peek() > window) recent.Dequeue();
    }
}
