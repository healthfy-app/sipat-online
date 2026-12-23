namespace SipatOnline.Identity.Infrastructure.Signup;

/// <summary>How the public side of the signup behaves, and how long what was asked there is kept.</summary>
public sealed class SignupOptions
{
    public const string SectionName = "SipatOnline:Signup";

    /// <summary>How long whether a company's login page offers a way to sign up is kept: every visit to the login page asks it.</summary>
    public TimeSpan AvailabilityKept { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>How long a request nobody decided waits.</summary>
    public TimeSpan PendingKept { get; set; } = TimeSpan.FromDays(60);

    /// <summary>How long the receipt of a refused one lasts.</summary>
    public TimeSpan RefusedKept { get; set; } = TimeSpan.FromDays(30);
}
