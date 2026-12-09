namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>The logins and registrations of the company that already belong to someone.</summary>
public sealed record SignupTaken(ISet<string> Logins, ISet<string> Registrations);
