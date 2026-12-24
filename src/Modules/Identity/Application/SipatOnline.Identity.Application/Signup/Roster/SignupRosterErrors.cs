using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Signup.Roster;

/// <summary>The refusals of the HR list: of the whole sheet, and of one line of it.</summary>
public static class SignupRosterErrors
{
    public const int MaximumRows = 2000;
    public const int MaximumLines = 20_000;

    public static DomainError TooMany { get; } = new("signup.roster.too_many", $"Envie até {MaximumRows} linhas por vez.");
    public static DomainError Full { get; } = new("signup.roster.full", string.Create(Portuguese.Culture, $"A lista aceita até {MaximumLines:N0} pessoas."));
    public static DomainError Failed { get; } = new("signup.roster.failed", "Não foi possível gravar a lista. Nada foi alterado; tente de novo.");
    public static DomainError NotFound { get; } = new("signup.roster.not_found", "Essa linha não está mais na lista.", ErrorKind.NotFound);

    /// <summary>Why one line of the sheet was left out; the others go on.</summary>
    public const string RegistrationMissing = "Falta a matrícula, ou ela não é válida.";

    public const string NameMissing = "Falta o nome completo, ou ele tem caracteres que não são letras.";

    public static string Repeated(string registration) => $"Matrícula repetida na planilha: {registration}.";

    public static string UnitUnknown(string unit) => $"A unidade “{unit.Trim()}” não está cadastrada na empresa.";

    public static string SectorUnknown(string sector) => $"O setor “{sector.Trim()}” não está cadastrado na empresa.";
}
