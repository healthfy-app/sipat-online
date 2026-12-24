using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Participants;

namespace SipatOnline.Identity.Domain.Import;

/// <summary>
/// Someone of the company as the import reads them and changes them while it plans, so a line sees what the lines before
/// it changed. The login never changes. <c>PlacedAt</c> is the unit they were in before the sheet, which says whether they
/// are within reach.
/// </summary>
public sealed class ImportPerson(Guid id, string login, string normalizedLogin, CompanyLevel level, PersonRecord record)
{
    public Guid Id { get; } = id;

    public string Login { get; } = login;

    public string NormalizedLogin { get; } = normalizedLogin;

    public CompanyLevel Level { get; } = level;

    public Guid? PlacedAt { get; } = record.UnitId;

    /// <summary>What they have now, with what the lines read so far changed.</summary>
    public PersonRecord Record { get; private set; } = record;

    /// <summary>The state of the person the sheet read: the save is refused when they are in another one by then.</summary>
    public string? Version { get; init; }

    public bool DisplayNameLocked { get; init; }

    /// <summary>The password as it is kept, to tell whether the one of the sheet is already theirs.</summary>
    public string? PasswordHash { get; init; }

    public string DisplayName => Record.DisplayName;

    public string? RegistrationNumber => Record.RegistrationNumber;

    public Guid? UnitId => Record.UnitId;

    public Guid? SectorId => Record.SectorId;

    /// <summary>Takes what a line of whoever imports informs; whether anything of them is different now.</summary>
    public bool Take(SheetLine line, LinePlace place, ImportCompany company)
    {
        var before = Record;
        var keepsEmail = !RecordEmail.IsTheirsToChange(company.Reach, Level, PlacedAt, Id == company.Me);
        Record = before.With(line, place, DisplayNameLocked, keepsEmail);
        return Record != before;
    }
}
