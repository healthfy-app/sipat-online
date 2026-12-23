using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Participants;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Import;

/// <summary>The company a sheet is read against, as whoever imports reaches it.</summary>
public sealed class ImportCompany
{
    private readonly IReadOnlyList<PlacementMove> placedBefore;

    /// <param name="defaultUnit">Where whoever comes without a unit goes, when there is such a unit.</param>
    public ImportCompany(TenantId tenant, ImportRoster roster, CompanyReach reach, Guid? me, Guid? defaultUnit)
    {
        Tenant = tenant;
        People = roster.People.ToDictionary(person => person.NormalizedLogin, StringComparer.Ordinal);
        // the names of the people reached: a coordinator is not told that someone of another unit has a name
        ParticipantNameKeys = roster.People.Where(person => reach.Covers(person.UnitId))
            .Select(person => ProfileText.CatalogKey(ProfileText.PersonName(person.DisplayName))).ToHashSet(StringComparer.Ordinal);
        // a registration number stored on two people (data from before the import existed) belongs to no one in particular
        Registrations = roster.People.Where(person => person.RegistrationNumber is not null)
            .GroupBy(person => person.RegistrationNumber!, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => new RegistrationOwner(group.Count() == 1 ? group.Single() : null, null), StringComparer.Ordinal);
        Units = new ImportCatalog(roster.Units);
        Sectors = new ImportCatalog(roster.Sectors);
        Seats = roster.Seats;
        ParticipantRoleId = roster.ParticipantRoleId;
        Reach = reach;
        Me = me;
        DefaultUnit = defaultUnit;
        // where each person was before the sheet: someone it moves gets the trainings of where they go
        placedBefore = roster.People.Select(person => new PlacementMove(person.Id, person.UnitId, person.SectorId)).ToArray();
    }

    public TenantId Tenant { get; }

    /// <summary>Everyone of the company, by the login as logins are compared.</summary>
    public IReadOnlyDictionary<string, ImportPerson> People { get; }

    /// <summary>The names, as names are compared, of the people within reach.</summary>
    public IReadOnlySet<string> ParticipantNameKeys { get; }

    public IReadOnlyDictionary<string, RegistrationOwner> Registrations { get; }

    public ImportCatalog Units { get; }

    public ImportCatalog Sectors { get; }

    public CompanySeats? Seats { get; }

    /// <summary>The role new people get; null when the platform has none.</summary>
    public Guid? ParticipantRoleId { get; }

    public CompanyReach Reach { get; }

    public Guid? Me { get; }

    public Guid? DefaultUnit { get; }

    /// <summary>Who the sheet moved to another unit or sector, with where they were.</summary>
    public IReadOnlyList<PlacementMove> Moved()
    {
        var now = People.Values.ToDictionary(person => person.Id);
        return placedBefore.Where(before => now.TryGetValue(before.ParticipantId, out var person)
            && (person.UnitId != before.UnitId || person.SectorId != before.SectorId)).ToArray();
    }
}
