using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Identity.Application.Import;

/// <summary>
/// Someone of the company as the import reads them and changes them while it plans, so a line sees what the lines before
/// it changed. The login never changes. <c>PlacedAt</c> is the unit they were in before the sheet, which says whether they
/// are within reach.
/// </summary>
public sealed class ImportPerson(Guid id, string login, string normalizedLogin, CompanyLevel level, Guid? unitId)
{
    public Guid Id { get; } = id;

    public string Login { get; } = login;

    public string NormalizedLogin { get; } = normalizedLogin;

    public CompanyLevel Level { get; } = level;

    public Guid? PlacedAt { get; } = unitId;


    /// <summary>The state of the person the sheet read: the save is refused when they are in another one by then.</summary>
    public string? Version { get; init; }

    public bool DisplayNameLocked { get; init; }

    /// <summary>The password as it is kept, to tell whether the one of the sheet is already theirs.</summary>
    public string? PasswordHash { get; init; }

    public required string DisplayName { get; set; }

    public string? RegistrationNumber { get; set; }

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public Guid? UnitId { get; set; } = unitId;

    public Guid? SectorId { get; set; }
}
