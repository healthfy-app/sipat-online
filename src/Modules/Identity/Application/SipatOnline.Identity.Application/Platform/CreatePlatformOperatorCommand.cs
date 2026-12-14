namespace SipatOnline.Identity.Application.Platform;

public sealed record CreatePlatformOperatorCommand(string? LoginIdentifier, string? DisplayName, string? InitialPassword);
