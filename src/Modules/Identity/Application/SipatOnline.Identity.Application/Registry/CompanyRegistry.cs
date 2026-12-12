namespace SipatOnline.Identity.Application.Registry;

public sealed record CompanyRegistry(IReadOnlyList<RegistryItem> Units, IReadOnlyList<RegistryItem> Sectors, ProfileRules Rules, IReadOnlyList<UnitSector> UnitSectors,
    // how many participants the company may have, as it was sold; null is no limit
    int? MaxPeople = null,
    // the collaborators with access, and how many of them are of no unit (none while the company has no unit in use)
    int People = 0, int Unplaced = 0,
    // who coordinates each unit; only for who reaches the whole company
    IReadOnlyList<UnitCoordinatorName>? Coordinators = null);
