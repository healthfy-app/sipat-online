namespace SipatOnline.Identity.Infrastructure.Platform;

internal sealed record UserDirectoryRow(
    Guid Id,
    Guid TenantId,
    string TenantKey,
    string TenantName,
    string LoginIdentifier,
    string DisplayName,
    bool IsActive,
    DateTimeOffset CreatedAt);
