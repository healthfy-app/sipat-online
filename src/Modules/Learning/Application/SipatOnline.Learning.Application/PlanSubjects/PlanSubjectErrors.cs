using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.PlanSubjects;

/// <summary>The refusals of what each plan offers and of whose an assunto is, besides the ones of the plan itself (PlanErrors).</summary>
public static class PlanSubjectErrors
{

    public static DomainError SubjectNotFound { get; } = new("tenant.subject.not_found", "O assunto não foi encontrado.", ErrorKind.NotFound);
}
