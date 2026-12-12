namespace SipatOnline.Identity.Endpoints.Signup;

/// <summary>The receipt the device drew when it sent the form.</summary>
public sealed record SignupStatusRequest(string? Receipt);
