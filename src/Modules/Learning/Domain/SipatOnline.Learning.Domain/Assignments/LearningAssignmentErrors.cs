using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Assignments;

/// <summary>The refusals of the rules of a day given to a participant.</summary>
public static class LearningAssignmentErrors
{
    public static DomainError IdentitiesRequired { get; } =
        new("learning.assignment.identities_required", "A empresa, o conteúdo e o participante da atribuição são obrigatórios.");

    public static DomainError DateRequired { get; } = new("learning.assignment.date_required", "A data da atribuição é obrigatória.");
}
