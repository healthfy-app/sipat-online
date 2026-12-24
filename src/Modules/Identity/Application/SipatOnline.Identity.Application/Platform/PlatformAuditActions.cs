namespace SipatOnline.Identity.Application.Platform;

/// <summary>How the history of a company writes what the operation did to it from the lists of every company.</summary>
public static class PlatformAuditActions
{
    /// <summary>The city, the contact or the address of a unit. The subject is the unit.</summary>
    public const string UnitCityChanged = "company.unit.city.changed";
    public const string UnitCityCleared = "company.unit.city.cleared";
}
