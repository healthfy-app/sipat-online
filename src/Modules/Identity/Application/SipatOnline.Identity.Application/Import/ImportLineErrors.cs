using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Import;

/// <summary>Why one line of the sheet is refused. The sheet goes on: the line is listed with the message, and the code is never shown.</summary>
public static class ImportLineErrors
{
    public static DomainError Unreadable { get; } =
        Line("unreadable", "A linha tem caracteres ilegíveis. Salve a planilha como .xlsx ou CSV UTF-8 e envie de novo.");

    public static DomainError LoginInScientificNotation { get; } = Line("login", ProfileText.ScientificNotationMessage);

    public static DomainError LoginTooLong { get; } = Line("login", "O login é longo demais.");

    public static DomainError InvalidEmail { get; } = Line("email", "O e-mail informado não é válido.");

    public static DomainError NameTooLong { get; } = Line("name", $"O nome deve ter no máximo {DisplayName.MaximumLength} caracteres.");

    public static DomainError NameMissing { get; } = Line("name", "Informe o nome.");

    /// <summary>Without a login, a name already in the company is most likely that person under an older login or registration.</summary>
    public static DomainError NameInCompany { get; } = Line("name", "Já existe um colaborador com esse nome. Informe o login para atualizar.");

    /// <summary>The only thing a coordinator reads about someone out of their reach: it says neither whose it is nor where they are.</summary>
    public static DomainError InUse { get; } =
        Line("in_use", "Esse login já está em uso na empresa. Peça ao administrador para trazer a pessoa para a sua unidade.");

    public static DomainError AdministratorKeeps { get; } = Line("above", "Quem cuida do cadastro dessa pessoa é o administrador da empresa.");

    public static DomainError AlreadyExists { get; } = Line("exists", "Já existe um colaborador com esse login ou matrícula.");

    public static DomainError NotYourUnit { get; } = Line("unit", "A unidade não é uma das suas.");

    public static DomainError UnitNameTooLong { get; } = Line("unit", $"O nome da unidade pode ter até {ImportCatalog.MaximumNameLength} caracteres.");

    public static DomainError UnitMissing { get; } = Line("unit", "Falta a unidade.");

    public static DomainError SectorNameTooLong { get; } = Line("sector", $"O nome do setor pode ter até {ImportCatalog.MaximumNameLength} caracteres.");

    public static DomainError PasswordRefused { get; } = Line("password", "A senha não atende aos requisitos.");

    public static DomainError RegistrationRequired { get; } = Line("required", "Falta a matrícula, obrigatória nesta empresa.");

    public static DomainError EmailRequired { get; } = Line("required", "Falta o e-mail, obrigatório nesta empresa.");

    public static DomainError PhoneRequired { get; } = Line("required", "Falta o telefone, obrigatório nesta empresa.");

    public static DomainError UnitRequired { get; } = Line("required", "Falta a unidade, obrigatória nesta empresa.");

    public static DomainError SectorRequired { get; } = Line("required", "Falta o setor, obrigatório nesta empresa.");

    private static DomainError RegistrationOfAnother { get; } = Line("registration", "A matrícula pertence a outro colaborador.");

    /// <summary>A registration someone else has. A coordinator reads only that the login is in use.</summary>
    public static DomainError RegistrationTaken(bool wholeCompany) => wholeCompany ? RegistrationOfAnother : InUse;

    public static DomainError RegistrationRepeated(int row) => Line("registration", $"Matrícula repetida: a linha {row} já tem essa matrícula.");

    public static DomainError PersonRepeated(int row) => Line("repeated", $"Linha repetida: essa pessoa já está na linha {row}.");

    public static DomainError LoginRepeated(int row) => Line("repeated", $"Login repetido: a linha {row} já usa esse login.");

    public static DomainError NameRepeated(int row) =>
        Line("repeated", $"Nome repetido: a linha {row} já tem esse nome. Informe o login para diferenciar.");

    private static DomainError Line(string reason, string message) => new($"import.line.{reason}", message);
}
