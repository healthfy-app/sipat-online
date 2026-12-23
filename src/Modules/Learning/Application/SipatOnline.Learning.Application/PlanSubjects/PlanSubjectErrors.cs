using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.PlanSubjects;

/// <summary>The refusals of what each plan offers and of whose an assunto is.</summary>
public static class PlanSubjectErrors
{
    public static DomainError PlanInvalid { get; } = new("tenant.plan.invalid", $"Escolha um plano válido: {PlanCatalog.Names}.");

    public static DomainError SubjectNotFound { get; } = new("tenant.subject.not_found", "O assunto não foi encontrado.", ErrorKind.NotFound);

    public static DomainError CompanyNotFound { get; } = new("tenant.plan.not_found", "A empresa não foi encontrada.", ErrorKind.NotFound);
}
