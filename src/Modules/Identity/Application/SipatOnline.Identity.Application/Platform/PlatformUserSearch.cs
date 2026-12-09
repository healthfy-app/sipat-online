namespace SipatOnline.Identity.Application.Platform;

/// <summary>A page of accounts; the search and the role already trimmed, null when not asked.</summary>
public sealed record PlatformUserSearch(Guid? TenantId, string? Search, string? Role, int Offset, int Limit);
