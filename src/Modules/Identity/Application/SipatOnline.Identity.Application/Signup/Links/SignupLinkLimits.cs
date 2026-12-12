namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>How far the links of a company go.</summary>
public static class SignupLinkLimits
{
    public const int MaximumLinks = 50;
    public const int MaximumPlaces = 20_000;
    public const int MaximumNameLength = 80;

    /// <summary>The furthest date a link may be given: a year ahead, with its last day.</summary>
    public static readonly TimeSpan LongestLife = TimeSpan.FromDays(366);
}
