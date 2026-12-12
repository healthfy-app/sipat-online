namespace SipatOnline.BuildingBlocks.Application.Plans;

/// <summary>The first plan that has each feature; every plan above has it too. The one place where the plans are told apart.</summary>
public static class PlanFeatures
{
    public static CompanyPlan From(PlanFeature feature) => feature switch
    {
        PlanFeature.Grid => CompanyPlan.Prata,
        PlanFeature.Branding or PlanFeature.Certificate => CompanyPlan.Ouro,
        _ => CompanyPlan.Diamante
    };

    public static bool Includes(CompanyPlan plan, PlanFeature feature) => plan >= From(feature);
}
