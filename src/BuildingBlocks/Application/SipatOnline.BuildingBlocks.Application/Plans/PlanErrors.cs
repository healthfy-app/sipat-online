using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.BuildingBlocks.Application.Plans;

/// <summary>What is said of a plan, whichever module asks for it.</summary>
public static class PlanErrors
{
    /// <summary>The name sent is of no plan.</summary>
    public static DomainError Invalid { get; } = new("tenant.plan.invalid", $"Escolha um plano válido: {PlanCatalog.Names}.");

    /// <summary>The company whose plan, or whose part of a plan, was to change is not there.</summary>
    public static DomainError CompanyNotFound { get; } = new("tenant.plan.not_found", "A empresa não foi encontrada.", ErrorKind.NotFound);

    /// <summary>The usual words for a part of a plan the company does not have, by the first plan with it.</summary>
    public static string OnlyFrom(CompanyPlan plan) =>
        plan == CompanyPlan.Diamante ? $"Disponível no plano {plan}." : $"Disponível a partir do plano {plan}.";
}
