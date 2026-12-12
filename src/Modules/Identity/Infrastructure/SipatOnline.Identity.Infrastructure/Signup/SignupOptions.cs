namespace SipatOnline.Identity.Infrastructure.Signup;

/// <summary>How the public side of the signup behaves.</summary>
public sealed class SignupOptions
{
    public const string SectionName = "SipatOnline:Signup";

    /// <summary>How long whether a company's login page offers a way to sign up is kept: every visit to the login page asks it.</summary>
    public TimeSpan AvailabilityKept { get; set; } = TimeSpan.FromSeconds(30);
}
