using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Addresses;

namespace SipatOnline.Tenancy.Infrastructure;

/// <summary>
/// Which company a subdomain belongs to, kept for a few seconds: every request resolves its company by host,
/// and the answer almost never changes. Saving or creating a company forgets its entry on this instance;
/// another instance sees the change after <see cref="TenancyOptions.HostCacheLifetime"/> at most.
/// </summary>
public sealed class TenantHostCache(TimeProvider clock, IOptions<TenancyOptions> options)
{
    private readonly ConcurrentDictionary<string, Entry> entries = new(StringComparer.Ordinal);

    /// <summary>The active tenant for that key, company or partner, or null when there is none (unknown or deactivated).</summary>
    public async Task<HostTenant?> GetActiveAsync(
        string key,
        Func<CancellationToken, Task<HostTenant?>> load,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        if (entries.TryGetValue(key, out var cached) && cached.ExpiresAt > now)
        {
            return cached.Tenant;
        }

        var tenant = await load(cancellationToken);
        if (entries.Count >= MaximumEntries) DropExpired(now);
        entries[key] = new Entry(tenant, now.Add(options.Value.HostCacheLifetime));
        return tenant;
    }

    public void Forget(string key) => entries.TryRemove(key, out _);

    // an address made up by whoever scans the subdomains is kept too (as "none"): past this many, the ones out of date go
    private const int MaximumEntries = 10_000;

    private void DropExpired(DateTimeOffset now)
    {
        foreach (var (key, entry) in entries)
        {
            if (entry.ExpiresAt <= now) entries.TryRemove(key, out _);
        }
    }

    private sealed record Entry(HostTenant? Tenant, DateTimeOffset ExpiresAt);
}
