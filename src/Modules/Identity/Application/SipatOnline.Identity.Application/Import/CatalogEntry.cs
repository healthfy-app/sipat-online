namespace SipatOnline.Identity.Application.Import;

/// <summary>A unit or a sector the company has. <c>NameKey</c> is the name as names are compared; a deactivated one can come back.</summary>
public sealed record CatalogEntry(Guid Id, string NameKey, bool IsActive);
