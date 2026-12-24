namespace SipatOnline.Identity.Domain.Signup;

/// <summary>What a link may be, as its form says; how many a company may have, and how large, is the configuration of the platform.</summary>
public static class SignupLinkLimits
{
    public const int MaximumNameLength = 80;

    /// <summary>The furthest date a link may be given: a year ahead, with its last day.</summary>
    public const int LongestLifeDays = 366;
}
