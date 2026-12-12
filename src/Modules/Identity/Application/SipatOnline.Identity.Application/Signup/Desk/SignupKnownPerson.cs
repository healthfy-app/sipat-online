namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>Someone the company already has, as the alerts check against them.</summary>
public sealed record SignupKnownPerson(string DisplayName, string NormalizedLogin, string? Registration, Guid? UnitId);
