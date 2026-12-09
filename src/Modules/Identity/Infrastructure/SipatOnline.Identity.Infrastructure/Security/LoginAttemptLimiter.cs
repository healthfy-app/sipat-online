using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using SipatOnline.Identity.Application.Sessions;
using SipatOnline.Infrastructure.Identity;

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
    private const int PurgeOneIn = 100;

    public async Task<bool> TryAcquireAsync(string host, string? loginIdentifier, CancellationToken cancellationToken)
    {
        var address = host.TrimEnd('.').ToLowerInvariant();
        var login = (loginIdentifier ?? string.Empty).Trim().ToUpperInvariant();
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{address}|{login}")));
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var windowStart = new DateTimeOffset(
            now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, TimeSpan.Zero);
        var count = await counter.IncrementAsync(key, windowStart, cancellationToken);
        if (Random.Shared.Next(PurgeOneIn) == 0)
        {
            await counter.PurgeBeforeAsync(windowStart - options.Value.Retention, cancellationToken);
        }

        return count <= options.Value.PerLoginPerMinute;
    }
}
