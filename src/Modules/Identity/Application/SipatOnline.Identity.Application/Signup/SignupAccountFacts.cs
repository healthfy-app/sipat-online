namespace SipatOnline.Identity.Application.Signup;

/// <summary>The account a request became, while it is active.</summary>
public sealed record SignupAccountFacts(string? Login, string Name, Guid? UnitId, Guid? SectorId);
