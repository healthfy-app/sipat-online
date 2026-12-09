namespace SipatOnline.Infrastructure.Signup;

/// <summary>What someone of the company puts right in a request before letting it in.</summary>
public sealed record SignupCorrection(string? Name, string? Registration, Guid? UnitId, Guid? SectorId);
