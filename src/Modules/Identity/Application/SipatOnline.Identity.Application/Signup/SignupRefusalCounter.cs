using System.Security.Cryptography;
using System.Text;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Sessions;
using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>
/// The refusals that tell who exists (a registration taken, a name not on the list), counted for one address in one
/// minute: a whole factory behind one address gets through, someone trying numbers one by one does not get far. By the
/// door of the login page, so many forms a minute from one address, and no more.
/// </summary>
public sealed class SignupRefusalCounter(ILoginAttemptCounter attempts, SignupLimitOptions limits, TimeProvider clock)
{
    /// <summary>Why the address is not answered now, or null when it is.</summary>
    public async Task<DomainError?> HoldAsync(TenantId tenant, string address, SignupLinkState link, CancellationToken cancellationToken)
    {
        var (refusals, minute) = Refusals(tenant, address, clock.GetUtcNow().UtcDateTime);
        if (await attempts.CountAsync(refusals, minute, cancellationToken) >= limits.RefusalsPerMinute) return SignupErrors.TooMany;
        if (!link.AtLogin) return null;
        // anyone who knows the company's address can send a form here: so many from one address in a minute, and no more
        var (forms, now) = SignupDoor.Forms(tenant, address, clock.GetUtcNow().UtcDateTime);
        return await attempts.IncrementAsync(forms, now, cancellationToken) > limits.DoorFormsPerMinute ? SignupErrors.Busy : null;
    }

    /// <summary>The refusal, counted; past the limit of the minute, the answer is only that there were too many.</summary>
    public async Task<DomainError> CountedAsync(TenantId tenant, string address, DomainError refusal, CancellationToken cancellationToken)
    {
        var (key, minute) = Refusals(tenant, address, clock.GetUtcNow().UtcDateTime);
        return await attempts.IncrementAsync(key, minute, cancellationToken) > limits.RefusalsPerMinute ? SignupErrors.TooMany : refusal;
    }

    /// <summary>Where the refusals of an address are counted, this minute.</summary>
    public static (string Key, DateTimeOffset Minute) Refusals(TenantId tenant, string address, DateTime now) =>
        (Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"signup|{tenant.Value:D}|{address}"))),
            new DateTimeOffset(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, TimeSpan.Zero));
}
