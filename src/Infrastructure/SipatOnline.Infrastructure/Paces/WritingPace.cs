using System.Collections.Concurrent;
using Microsoft.Extensions.Options;

namespace SipatOnline.Infrastructure.Paces;

/// <summary>
/// How fast each person puts something before the others: one budget for the chat, the comments, the help and the changes
/// of picture and character, kept in memory. One per API instance.
/// </summary>
public sealed class WritingPace(IOptions<WritingPaceOptions> options, TimeProvider clock)
{
    private readonly ConcurrentDictionary<Guid, Queue<DateTimeOffset>> writes = new();

    /// <summary>False when the person already wrote all that the window takes.</summary>
    public bool MayWrite(Guid user)
    {
        var limits = options.Value;
        var now = clock.GetUtcNow();
        var recent = writes.GetOrAdd(user, _ => new Queue<DateTimeOffset>());
        lock (recent)
        {
            while (recent.Count > 0 && now - recent.Peek() > limits.Window) recent.Dequeue();
            if (recent.Count >= limits.Writes) return false;
            recent.Enqueue(now);
            return true;
        }
    }
}
