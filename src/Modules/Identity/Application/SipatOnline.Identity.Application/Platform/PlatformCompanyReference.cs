using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>One company, by what names it, and whether it still is a client.</summary>
public sealed record PlatformCompanyReference(TenantId Id, string Key, string Name, bool IsActive);
