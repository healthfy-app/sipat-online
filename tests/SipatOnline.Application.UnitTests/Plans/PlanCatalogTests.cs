using SipatOnline.BuildingBlocks.Application.Plans;

namespace SipatOnline.Application.UnitTests.Plans;

public sealed class PlanCatalogTests
{
    [Theory]
    [InlineData("Bronze", true, CompanyPlan.Bronze)]
    [InlineData("prata", true, CompanyPlan.Prata)]
    [InlineData("OURO", true, CompanyPlan.Ouro)]
    [InlineData("Diamante", true, CompanyPlan.Diamante)]
    // no name is no plan, and leaves the smallest one
    [InlineData(null, false, CompanyPlan.Bronze)]
    [InlineData("Platina", false, null)]
    [InlineData("", false, null)]
    // a number reads as an enum value, and is still not a plan
    [InlineData("7", false, null)]
    public void Plan_names_read_without_case_and_nothing_else(string? name, bool accepted, CompanyPlan? expected)
    {
        Assert.Equal(accepted, PlanCatalog.TryParse(name, out var plan));
        if (expected is { } wanted) Assert.Equal(wanted, plan);
    }

    [Fact]
    public void Names_list_every_plan_in_order() => Assert.Equal("Bronze, Prata, Ouro ou Diamante", PlanCatalog.Names);
}
