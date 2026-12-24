namespace SipatOnline.Identity.Application.Registry;

/// <summary>How the history of a company writes what was done to its units and sectors.</summary>
public static class RegistryAuditActions
{
    /// <summary>Names added to a list, however many at once. The subject is the company.</summary>
    public const string UnitAdded = "identity.registry.unit_added";
    public const string SectorAdded = "identity.registry.sector_added";

    public const string UnitUpdated = "identity.registry.unit_updated";
    public const string SectorUpdated = "identity.registry.sector_updated";

    /// <summary>Taken off the list: deleted, or only put away when it was in use.</summary>
    public const string UnitRemoved = "identity.registry.unit_removed";
    public const string SectorRemoved = "identity.registry.sector_removed";

    /// <summary>Sectors put inside a unit, and one taken out of it. The subject is the unit.</summary>
    public const string UnitSectorAdded = "identity.registry.unit_sector_added";
    public const string UnitSectorRemoved = "identity.registry.unit_sector_removed";
}
