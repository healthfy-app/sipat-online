namespace SipatOnline.Identity.Infrastructure.Security;

/// <summary>How many logins a minute: per network address only as a flood guard, per login as the brute-force guard.</summary>
public sealed class LoginRateLimitOptions
{
    public const string SectionName = "SipatOnline:LoginRateLimit";

    /// <summary>High: a whole factory signs in through one network address at the start of a shift.</summary>
    public int PerAddressPerMinute { get; set; } = 300;

    /// <summary>The tries of one login, at one address, in one minute.</summary>
    public int PerLoginPerMinute { get; set; } = 10;

    /// <summary>How long the counts of the minutes gone by are kept before they are swept.</summary>
    public TimeSpan Retention { get; set; } = TimeSpan.FromHours(1);

    /// <summary>One login in so many sweeps the counts past their time.</summary>
    public int SweepOneIn { get; set; } = 100;

    public bool IsValid => PerAddressPerMinute > 0 && PerLoginPerMinute > 0 && Retention > TimeSpan.Zero && SweepOneIn > 0;
}
