namespace SipatOnline.Identity.Application.Registry;

public sealed record CompanyRegistry(IReadOnlyList<RegistryItem> Units, IReadOnlyList<RegistryItem> Sectors, IReadOnlyList<UnitSector> UnitSectors,
    // how many participants the company may have, as it was sold; null is no limit
    int? MaxPeople = null,
    // the collaborators with access, and how many of them are of no unit (none while the company has no unit in use)
    int People = 0, int Unplaced = 0,
    // who coordinates each unit; only for who reaches the whole company
    IReadOnlyList<UnitCoordinatorName>? Coordinators = null)
{
    /// <summary>
    /// What a company could ask of each person's record, which nobody used. A Colaboradores page opened before this version still
    /// looks here to draw itself, and would go blank without it. To be deleted after the next production.
    /// </summary>
    public IReadOnlyDictionary<string, bool> Rules { get; } = new Dictionary<string, bool>();
}
