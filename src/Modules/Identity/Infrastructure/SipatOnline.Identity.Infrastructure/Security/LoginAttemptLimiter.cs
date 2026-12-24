using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Sessions;

namespace SipatOnline.Identity.Infrastructure.Security;

/// <summary>
/// Login limits. A whole factory signs in through one NAT address at the start of a shift, so the per-address
/// limit (the "identity-auth" policy) is high and the brute-force guard is per account: host + login identifier.
/// The per-account count lives in the database, so every API instance shares the same budget.
/// </summary>
public sealed class LoginAttemptLimiter(
    ILoginAttemptCounter counter,
    IOptions<LoginRateLimitOptions> options,
    TimeProvider timeProvider) : ILoginThrottle
{
    public async Task<bool> TryAcquireAsync(string host, string? loginIdentifier, CancellationToken cancellationToken)
    {
        var address = host.TrimEnd('.').ToLowerInvariant();
        var login = (loginIdentifier ?? string.Empty).Trim().ToUpperInvariant();
        var (key, minute) = MinuteWindow.Of($"{address}|{login}", timeProvider.GetUtcNow());
        var count = await counter.IncrementAsync(key, minute, cancellationToken);
        if (Random.Shared.Next(options.Value.SweepOneIn) == 0)
        {
            await counter.PurgeBeforeAsync(minute - options.Value.Retention, cancellationToken);
        }

        return count <= options.Value.PerLoginPerMinute;
    }
}
