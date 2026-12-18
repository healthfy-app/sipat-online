using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Infrastructure;

/// <summary>
/// A company's time of use, kept for a few seconds: every request of a closed or open company asks for it, and it almost never changes.
/// Saving the date forgets its entry on this instance; another instance sees the change after
/// <see cref="TenancyOptions.HostCacheLifetime"/> at most.
/// </summary>
public sealed class CompanyAccessCache(TimeProvider clock, IOptions<TenancyOptions> options)
{
    private readonly ConcurrentDictionary<Guid, Entry> entries = new();

    public async Task<CompanyAccess> GetAsync(
        Guid tenantId,
        Func<CancellationToken, Task<CompanyAccess>> load,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        if (entries.TryGetValue(tenantId, out var cached) && cached.ExpiresAt > now)
        {
            return cached.Access;
        }

        var access = await load(cancellationToken);
        entries[tenantId] = new Entry(access, now.Add(options.Value.HostCacheLifetime));
        return access;
    }

    public void Forget(Guid tenantId) => entries.TryRemove(tenantId, out _);

    private sealed record Entry(CompanyAccess Access, DateTimeOffset ExpiresAt);
}
