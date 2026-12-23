using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Visits;

namespace SipatOnline.Tenancy.Infrastructure.Adapters;

/// <summary>The visits of the last hours, in this instance's memory: after a restart, or in another instance, the first one counts again.</summary>
public sealed class MemoryRecentVisits(IMemoryCache memory, IOptions<TenancyOptions> options, TimeProvider clock) : IRecentVisits
{
    public bool IsFirst(string visitor, TenantId company)
    {
        var key = $"company-entry:{visitor}:{company.Value:N}";
        if (memory.TryGetValue(key, out _)) return false;
        memory.Set(key, true, clock.GetUtcNow() + options.Value.VisitWindow);
        return true;
    }
}
