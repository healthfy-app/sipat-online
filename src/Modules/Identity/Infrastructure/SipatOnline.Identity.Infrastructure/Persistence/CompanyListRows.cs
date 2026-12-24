using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Registry;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Identity.Infrastructure.Persistence;

/// <summary>The two lists of a company, its units and its sectors, read and added to the same way by the registry and by the sheet.</summary>
internal static class CompanyListRows
{
    public static IQueryable<ICompanyListRow> CompanyList(this PlatformDbContext db, TenantId tenant, RegistryKind kind) =>
        kind == RegistryKind.Unit ? db.CompanyUnits.OfCompany(tenant.Value) : db.CompanySectors.OfCompany(tenant.Value);

    public static void AddToList(this PlatformDbContext db, TenantId tenant, RegistryKind kind, RegistryEntry entry, DateTimeOffset createdAt)
    {
        ICompanyListRow row = kind == RegistryKind.Unit ? new CompanyUnitEntity() : new CompanySectorEntity();
        (row.Id, row.TenantId, row.CreatedAt) = (entry.Id, tenant.Value, createdAt);
        row.Write(entry);
        db.Add(row);
    }

    public static void Write(this ICompanyListRow row, RegistryEntry entry) =>
        (row.Name, row.NameKey, row.IsActive) = (entry.Name, entry.NameKey, entry.IsActive);
}
