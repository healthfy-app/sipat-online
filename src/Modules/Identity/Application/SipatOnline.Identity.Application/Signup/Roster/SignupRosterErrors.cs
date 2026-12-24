using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Signup.Roster;

public static class SignupRosterErrors
{
    public const int MaximumRows = 2000;
    public const int MaximumLines = 20_000;

    public static DomainError TooMany { get; } = new("signup.roster.too_many", $"Envie até {MaximumRows} linhas por vez.");
    public static DomainError Full { get; } = new("signup.roster.full", string.Create(Portuguese.Culture, $"A lista aceita até {MaximumLines:N0} pessoas."));
    public static DomainError Failed { get; } = new("signup.roster.failed", "Não foi possível gravar a lista. Nada foi alterado; tente de novo.");
    public static DomainError NotFound { get; } = new("signup.roster.not_found", "Essa linha não está mais na lista.", ErrorKind.NotFound);
}
