namespace SipatOnline.Identity.Application.Import;

/// <summary>A unit or a sector the sheet adds to the company's list. <c>Reactivate</c>: it existed, deactivated, and comes back.</summary>
public sealed record CatalogAddition(Guid Id, string Name, bool Reactivate);
