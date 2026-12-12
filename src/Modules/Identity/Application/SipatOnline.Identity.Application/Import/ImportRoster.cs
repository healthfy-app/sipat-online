namespace SipatOnline.Identity.Application.Import;

/// <summary>
/// The company as the import reads it: everyone of it, its units and sectors, what it requires of a new person and how
/// many more fit (null: it has no limit). <c>ParticipantRoleId</c>: the role new people get; null when the platform has
/// none, and then nobody new can be saved.
/// </summary>
public sealed record ImportRoster(
    Guid? ParticipantRoleId,
    IReadOnlyList<ImportPerson> People,
    IReadOnlyList<CatalogEntry> Units,
    IReadOnlyList<CatalogEntry> Sectors,
    RequiredProfileFields Rules,
    CompanySeats? Seats);
