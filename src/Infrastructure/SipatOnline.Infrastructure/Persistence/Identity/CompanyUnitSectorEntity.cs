namespace SipatOnline.Infrastructure.Persistence.Identity;

/// <summary>
/// A sector that exists inside a unit (the HR of Minas). The sector's name is one for the whole company, so the HR of
/// Minas and the HR of São Paulo are the same sector in two units.
/// </summary>
public sealed class CompanyUnitSectorEntity
{
    public Guid UnitId { get; set; }

    public Guid SectorId { get; set; }

    public Guid TenantId { get; set; }
}
