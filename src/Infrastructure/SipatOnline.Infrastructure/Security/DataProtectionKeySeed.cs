using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Infrastructure.Security;

/// <summary>
/// The first key of the ring, which seals the sessions and the links of every instance. It lasts what a key of the framework
/// lasts; the next ones the framework makes by itself.
/// </summary>
public sealed class DataProtectionKeySeed(PlatformDbContext dbContext, IKeyManager keys, IOptions<KeyManagementOptions> options, TimeProvider clock)
    : IDatabaseSeed
{
    /// <summary>
    /// Serializes concurrent callers (two db-init runs) with a transaction-scoped advisory lock, so exactly one of them
    /// creates the first key.
    /// </summary>
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(hashtext('sipat.dataprotection'))", cancellationToken);
        var now = clock.GetUtcNow();
        if (!keys.GetAllKeys().Any(key => !key.IsRevoked && key.ExpirationDate > now)) keys.CreateNewKey(now, now + options.Value.NewKeyLifetime);
        await transaction.CommitAsync(cancellationToken);
    }
}
