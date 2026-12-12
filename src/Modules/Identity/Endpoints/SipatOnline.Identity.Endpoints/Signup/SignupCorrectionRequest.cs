namespace SipatOnline.Identity.Endpoints.Signup;

/// <summary>What someone of the company puts right in a request before letting it in.</summary>
public sealed record SignupCorrectionRequest(string? Name, string? Registration, Guid? UnitId, Guid? SectorId);
