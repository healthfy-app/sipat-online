using System.Collections.Concurrent;
using Microsoft.Extensions.Options;

namespace SipatOnline.Tenancy.Infrastructure;

/// <summary>
/// A company's time of use and its name, kept for a few seconds: every request of a closed or open company asks for the
/// first, and every refusal of a closed one says the second; they almost never change. Saving the date or the name forgets
/// the entry on this instance; another instance sees the change after <see cref="TenancyOptions.HostCacheLifetime"/> at most.
/// </summary>
public sealed class CompanyAccessCache(TimeProvider clock, IOptions<TenancyOptions> options)
{
    private readonly ConcurrentDictionary<Guid, Entry> entries = new();

    public async Task<CachedCompanyAccess> GetAsync(
        Guid tenantId,
        Func<CancellationToken, Task<CachedCompanyAccess>> load,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        if (entries.TryGetValue(tenantId, out var cached) && cached.ExpiresAt > now)
        {
            return cached.Company;
        }

        var company = await load(cancellationToken);
        if (entries.Count >= MaximumEntries) DropExpired(now);
        entries[tenantId] = new Entry(company, now.Add(options.Value.HostCacheLifetime));
        return company;
    }

    public void Forget(Guid tenantId) => entries.TryRemove(tenantId, out _);

    // an address made up by whoever scans the subdomains is kept too (as "none"): past this many, the ones out of date go
    private const int MaximumEntries = 10_000;

    private void DropExpired(DateTimeOffset now)
    {
        foreach (var (key, entry) in entries)
        {
            if (entry.ExpiresAt <= now) entries.TryRemove(key, out _);
        }
    }

    private sealed record Entry(CachedCompanyAccess Company, DateTimeOffset ExpiresAt);
}
