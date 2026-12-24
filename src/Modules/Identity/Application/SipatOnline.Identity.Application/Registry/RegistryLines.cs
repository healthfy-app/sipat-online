using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Registry;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>The lines the history keeps about the units and sectors of a company, under the names in <see cref="RegistryAuditActions"/>.</summary>
public static class RegistryLines
{
    /// <summary>Names added to one of the lists.</summary>
    public static AuditRecord RegistryAdded(this AuditLines lines, TenantId company, RegistryKind kind) =>
        lines.Item(company, kind, RegistryAuditActions.UnitAdded, RegistryAuditActions.SectorAdded, company.Value);

    public static AuditRecord RegistryUpdated(this AuditLines lines, TenantId company, RegistryKind kind, Guid id) =>
        lines.Item(company, kind, RegistryAuditActions.UnitUpdated, RegistryAuditActions.SectorUpdated, id);

    public static AuditRecord RegistryRemoved(this AuditLines lines, TenantId company, RegistryKind kind, Guid id) =>
        lines.Item(company, kind, RegistryAuditActions.UnitRemoved, RegistryAuditActions.SectorRemoved, id);

    /// <summary>The sectors of a unit changed.</summary>
    public static AuditRecord UnitSectors(this AuditLines lines, TenantId company, string action, Guid unitId) =>
        lines.Item(company, RegistryKind.Unit, action, action, unitId);

    private static AuditRecord Item(this AuditLines lines, TenantId company, RegistryKind kind, string ofUnit, string ofSector, Guid subject) =>
        kind == RegistryKind.Unit ? lines.In(company, ofUnit, "company_unit", subject) : lines.In(company, ofSector, "company_sector", subject);
}
