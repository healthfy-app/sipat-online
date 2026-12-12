namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>How many wait and when the last one came: when this changes, the screens of the company read everything again.</summary>
public sealed record SignupPulse(int Waiting, DateTimeOffset? Latest);
