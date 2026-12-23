namespace SipatOnline.Identity.Infrastructure.Security;

/// <summary>How many wrong passwords lock an account and for how long, and how long a person stays signed in.</summary>
public sealed class AccountSecurityOptions
{
    public const string SectionName = "SipatOnline:AccountSecurity";

    /// <summary>The wrong passwords in a row that lock the account.</summary>
    public int TriesBeforeLockout { get; set; } = 5;

    /// <summary>
    /// How long a locked account waits. Short: the limit of each login (<see cref="LoginRateLimitOptions.PerLoginPerMinute"/>)
    /// already stops brute force, and a guessable registration number must not let anyone keep a colleague out for long.
    /// </summary>
    public TimeSpan Lockout { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>How long a session lasts without a request: who keeps using it stays in.</summary>
    public TimeSpan Session { get; set; } = TimeSpan.FromHours(8);

    /// <summary>How long a session outlives a deactivated account or a reset password (the framework's own 30 minutes is too long).</summary>
    public TimeSpan SessionCheckedEvery { get; set; } = TimeSpan.FromMinutes(5);

    public bool IsValid => TriesBeforeLockout > 0 && Lockout > TimeSpan.Zero && Session > TimeSpan.Zero && SessionCheckedEvery > TimeSpan.Zero;
}
