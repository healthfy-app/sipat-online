using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Baselines;

namespace SipatOnline.IntegrationTests.Platform;

/// <summary>
/// deploy/scripts/delete-company.sql promises to leave nothing of the company. Without a foreign key the delete of the company
/// passes with the rows of a forgotten table still there, so the model is what says which tables it has to reach.
/// </summary>
public sealed class DeletedCompanyTests
{
    [Fact]
    public void Every_table_of_a_company_goes_with_it()
    {
        var script = File.ReadAllText(Path.Combine(Snapshot.RepositoryRoot, "deploy", "scripts", "delete-company.sql"));
        using var context = new PlatformDbContextFactory().CreateDbContext([]);

        var forgotten = context.Model.GetEntityTypes()
            .Where(entity => IsOfACompany(entity) && !GoesWithTheScript(entity, script))
            .Select(entity => $"{entity.GetSchema()}.\"{entity.GetTableName()}\"")
            // their files live in the storage: the script refuses a company that owns one
            .Where(table => table != "learning.\"PlatformCourseVideos\"")
            .Order(StringComparer.Ordinal);

        Assert.Empty(forgotten);
    }

    private static bool IsOfACompany(IEntityType entity) => entity.GetProperties()
        .Any(property => property.Name.EndsWith("TenantId", StringComparison.Ordinal) || property.Name.EndsWith("CompanyId", StringComparison.Ordinal));

    /// <summary>Named in the script, or taken by the database together with a table that is.</summary>
    private static bool GoesWithTheScript(IEntityType entity, string script) =>
        script.Contains($"delete from {entity.GetSchema()}.\"{entity.GetTableName()}\"", StringComparison.Ordinal) ||
        entity.GetForeignKeys().Any(key => key.DeleteBehavior == DeleteBehavior.Cascade &&
            key.PrincipalEntityType != entity && GoesWithTheScript(key.PrincipalEntityType, script));
}
