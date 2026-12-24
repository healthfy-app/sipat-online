using Microsoft.Extensions.Caching.Memory;
using SipatOnline.Engagement.Application.Paces;

namespace SipatOnline.Engagement.Infrastructure.Paces;

/// <summary>Kept in memory: a restart may write a visit down once more, which is no harm.</summary>
public sealed class MemoryVisits(IMemoryCache cache) : IVisits
{
    public bool IsFirst(string visit, TimeSpan kept)
    {
        var key = $"visit:{visit}";
        if (cache.TryGetValue(key, out _)) return false;
        cache.Set(key, true, kept);
        return true;
    }
}
