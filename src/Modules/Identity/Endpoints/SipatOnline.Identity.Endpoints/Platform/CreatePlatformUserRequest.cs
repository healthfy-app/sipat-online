namespace SipatOnline.Identity.Endpoints.Platform;

public sealed record CreatePlatformUserRequest(
    Guid TenantId,
    string LoginIdentifier,
    string DisplayName,
    string InitialPassword,
    string Role);
