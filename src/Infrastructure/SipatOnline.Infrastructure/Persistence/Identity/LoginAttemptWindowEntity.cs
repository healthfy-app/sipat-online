namespace SipatOnline.Infrastructure.Persistence.Identity;

/// <summary>Failed-login budget of one account (hashed key) in one UTC minute, shared by every API instance.</summary>
public sealed class LoginAttemptWindowEntity
{
    /// <summary>SHA-256 hex of host and login identifier.</summary>
    public string Key { get; set; } = string.Empty;

    public DateTimeOffset WindowStart { get; set; }

    public int Count { get; set; }
}
