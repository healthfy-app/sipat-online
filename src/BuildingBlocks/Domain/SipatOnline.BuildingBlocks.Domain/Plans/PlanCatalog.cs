namespace SipatOnline.BuildingBlocks.Domain.Plans;

/// <summary>The names of the plans, as people write them and as the messages list them. Nowhere else spells them out.</summary>
public static class PlanCatalog
{
    /// <summary>"Bronze, Prata, Ouro ou Diamante": every plan, smallest first.</summary>
    public static string Names { get; } = string.Join(", ", Enum.GetNames<CompanyPlan>()[..^1]) + " ou " + Enum.GetNames<CompanyPlan>()[^1];

    /// <summary>A plan by its name, whatever the case. Nothing, or anything else, is no plan, and leaves the smallest.</summary>
    public static bool TryParse(string? value, out CompanyPlan plan)
    {
        var named = Choice.Of<CompanyPlan>(value);
        plan = named ?? CompanyPlan.Bronze;
        return named is not null;
    }
}
