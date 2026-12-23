using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.CompanyGames;

/// <summary>The refusals of the games a company makes for itself. The operation's are used as they are, and a copy can be changed.</summary>
public static class CompanyGameErrors
{
    /// <summary>It does not exist for the company: another company's answers the same.</summary>
    public static DomainError NotFound { get; } = new("learning.game_module.not_found", "O jogo não foi encontrado.", ErrorKind.NotFound);

    public static DomainError OfTheOperation { get; } =
        new("learning.game_module.not_yours", "Este jogo é da operação. Duplique-o para ter uma cópia sua e alterá-la.", ErrorKind.Forbidden);

    /// <summary>A coordinator changes only the ones they made.</summary>
    public static DomainError OfTheCompany { get; } =
        new("learning.game_module.not_yours", "Este jogo é da empresa. Duplique-o para ter uma cópia sua e alterá-la.", ErrorKind.Forbidden);

    public static DomainError InOthersTraining { get; } =
        new("learning.game_module.not_yours",
            "Este jogo também está em um treinamento que não é só das suas unidades. Duplique-o para ter uma cópia sua e alterá-la.", ErrorKind.Forbidden);
}
