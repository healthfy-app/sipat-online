using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Visits;

namespace SipatOnline.Tenancy.Infrastructure.Adapters;

/// <summary>The visits of the last hours, in this instance's memory: after a restart, or in another instance, the first one counts again.</summary>
public sealed class MemoryRecentVisits(IMemoryCache memory, IOptions<TenancyOptions> options, TimeProvider clock) : IRecentVisits
{
    public bool IsKnown(string visitor, TenantId company) => memory.TryGetValue(Key(visitor, company), out _);

    public void Remember(string visitor, TenantId company) => memory.Set(Key(visitor, company), true, clock.GetUtcNow() + options.Value.VisitWindow);

    private static string Key(string visitor, TenantId company) => $"company-entry:{visitor}:{company.Value:N}";
}
