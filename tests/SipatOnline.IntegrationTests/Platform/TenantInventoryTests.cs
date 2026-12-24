using SipatOnline.IntegrationTests.Baselines;

namespace SipatOnline.IntegrationTests.Platform;

/// <summary>
/// Which company column each entity has, read from the EF model (shadow properties included). The list is the work of
/// the global company filter: an entity that belongs to a company and has no column needs one, or a filter by its parent.
/// </summary>
public sealed class TenantInventoryTests
{
    [Fact]
    public void Every_entity_states_its_company_column()
    {
        var lines = TenantInventory.Lines();

        Assert.Contains("SipatEventEntity | TenantId | required", lines);
        Assert.Contains("PlatformCourseEntity | TenantId | optional", lines);
        Assert.Contains(lines, line => line.Contains("| OwnerTenantId | optional", StringComparison.Ordinal));
        Assert.Contains("CourseCategoryEntity | - | none | via -", lines);
        Assert.Contains(lines, line => line.Contains("| none | via ", StringComparison.Ordinal) && !line.EndsWith("via -", StringComparison.Ordinal));
        Snapshot.Match("tests/SipatOnline.IntegrationTests/Baselines/tenant-inventory.txt", lines);
    }
}
