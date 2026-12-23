using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>A page of accounts; the search and the role already trimmed, null when not asked.</summary>
public sealed record PlatformUserSearch(Guid? TenantId, string? Search, string? Role, PageRequest Page);
