namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>What a link may be, as its form says; how many and how large they may be is <see cref="SignupLimitOptions"/>.</summary>
public static class SignupLinkLimits
{
    public const int MaximumNameLength = 80;

    /// <summary>The furthest date a link may be given: a year ahead, with its last day.</summary>
    public const int LongestLifeDays = 366;
}
