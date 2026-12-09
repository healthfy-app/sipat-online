namespace SipatOnline.Identity.Endpoints.Signup;

/// <summary>The key the company writes for a link; empty, one is drawn.</summary>
public sealed record SignupKeyRequest(string? Key);
