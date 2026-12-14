namespace SipatOnline.Identity.Endpoints.Platform;

public sealed record CreatePlatformOperatorRequest(string? LoginIdentifier, string? DisplayName, string? InitialPassword);
