namespace SipatOnline.Identity.Application.Users;

public sealed record PlatformUserSummary(
    Guid Id,
    Guid TenantId,
    string TenantKey,
    string TenantName,
    string LoginIdentifier,
    string DisplayName,
    IReadOnlyList<string> Roles,
    bool IsActive,
    DateTimeOffset CreatedAt);
