using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Assignments;

/// <summary>The refusals of the rules of a day given to a participant.</summary>
public static class LearningAssignmentErrors
{
    public static DomainError IdentitiesRequired { get; } =
        new("learning.assignment.identities_required", "A empresa, o conteúdo e o participante da atribuição são obrigatórios.");

    public static DomainError DateRequired { get; } = new("learning.assignment.date_required", "A data da atribuição é obrigatória.");

    public static DomainError Invalid { get; } = new("learning.assignment.invalid", "A atribuição persistida é inválida.");

    public static DomainError Revoked { get; } = new("learning.assignment.revoked", "A atribuição já foi removida.");

    public static DomainError RevokeDateInvalid { get; } =
        new("learning.assignment.revoke_date_invalid", "A data de remoção é inválida.");
}
