using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Domain.Tenants;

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
        entries[key] = new Entry(tenant, now.Add(options.Value.HostCacheLifetime));
        return tenant;
    }

    public void Forget(string key) => entries.TryRemove(key, out _);

    private sealed record Entry(HostTenant? Tenant, DateTimeOffset ExpiresAt);
}

/// <summary>Whose an address is: a company, or a partner that takes care of companies.</summary>
public sealed record HostTenant(TenantId Id, TenantKind Kind);
