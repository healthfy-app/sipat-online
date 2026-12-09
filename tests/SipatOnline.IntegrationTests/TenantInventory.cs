using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using SipatOnline.Infrastructure;

namespace SipatOnline.IntegrationTests;

/// <summary>
/// One line per entity of the model: "Entity | column | required, optional or none", and for none the entities it points
/// to. The column is TenantId, else CompanyId, else any other property ending in one of them (OwnerTenantId). Building
/// the model opens no connection.
/// </summary>
internal static class TenantInventory
{
    public static IReadOnlyList<string> Lines()
    {
        using var context = new PlatformDbContextFactory().CreateDbContext([]);
        return context.Model.GetEntityTypes()
            .Select(Line)
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    private static string Line(IEntityType entity)
    {
        var column = entity.FindProperty("TenantId")
            ?? entity.FindProperty("CompanyId")
            ?? entity.GetProperties()
                .Where(property => property.Name.EndsWith("TenantId", StringComparison.Ordinal) || property.Name.EndsWith("CompanyId", StringComparison.Ordinal))
                .OrderBy(property => property.Name, StringComparer.Ordinal)
                .FirstOrDefault();

        return column is null
            ? $"{entity.DisplayName()} | - | none | via {Parents(entity)}"
            : $"{entity.DisplayName()} | {column.Name} | {(column.IsNullable ? "optional" : "required")}";
    }

    /// <summary>The entities it points to: an entity without a company column can be filtered by its parent's.</summary>
    private static string Parents(IEntityType entity)
    {
        var parents = entity.GetForeignKeys()
            .Select(foreignKey => foreignKey.PrincipalEntityType.DisplayName())
            .Where(parent => parent != entity.DisplayName())
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();
        return parents.Count == 0 ? "-" : string.Join(',', parents);
    }
}
