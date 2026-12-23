namespace SipatOnline.Identity.Application.Platform;

/// <summary>One company, by what names it, and whether it still is a client.</summary>
public sealed record PlatformCompanyReference(Guid Id, string Key, string Name, bool IsActive);
