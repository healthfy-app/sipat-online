using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.BuildingBlocks.Application.Plans;

/// <summary>
/// A refusal by the company's plan. It carries the feature, so the answer says which plan has it and the page offers the
/// upgrade instead of an error.
/// </summary>
public sealed record PlanRefusal(PlanFeature Feature, string Message, string Code = PlanRefusal.PlanRequired)
    : DomainError(Code, Message, ErrorKind.Forbidden)
{
    public const string PlanRequired = "sipat.plan_required";

    /// <summary>The refusal in the usual words, with the first plan that has the feature.</summary>
    public static PlanRefusal Of(PlanFeature feature)
    {
        var plan = PlanFeatures.From(feature);
        return new PlanRefusal(feature, plan == CompanyPlan.Diamante ? $"Disponível no plano {plan}." : $"Disponível a partir do plano {plan}.");
    }
}
