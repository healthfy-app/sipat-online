using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Domain.Users;

/// <summary>What an account and the texts of a profile say when what was given cannot be kept.</summary>
public static class UserErrors
{
    public static DomainError DisplayNameRequired { get; } = new("user.display_name.required", "O nome de exibição é obrigatório.");
    public static DomainError DisplayNameTooLong { get; } = new("user.display_name.maximum_length", $"O nome de exibição deve ter no máximo {DisplayName.MaximumLength} caracteres.");
    public static DomainError LoginRequired { get; } = new("user.login_identifier.required", "O login é obrigatório.");
    public static DomainError LoginInvalid { get; } = new("user.login_identifier.invalid", "O login contém caracteres inválidos.");
    public static DomainError LoginTooLong { get; } = new("user.login_identifier.maximum_length", $"O login deve ter no máximo {LoginIdentifier.MaximumLength} caracteres.");
    public static DomainError IdRequired { get; } = new("user.id.required", "O identificador interno do usuário é obrigatório.");
    public static DomainError TenantRequired { get; } = new("user.tenant.required", "A empresa da conta é obrigatória.");
    public static DomainError CreatedAtRequired { get; } = new("user.created_at.required", "A data de criação da conta é obrigatória.");
    public static DomainError Inactive { get; } = new("user.inactive", "Não é possível alterar um usuário inativo.", ErrorKind.Conflict);
    public static DomainError RegistrationInvalid { get; } = new("profile.registration.invalid", "A matrícula informada não é válida.");
    public static DomainError PhoneInvalid { get; } = new("profile.phone.invalid", "O telefone precisa ter DDD e 8 ou 9 dígitos.");
    public static DomainError EmailInvalid { get; } = new("profile.email.invalid", "O e-mail informado não é válido.");

    /// <summary>The digits Excel wrote as 1,23E+10 are already lost: only a new export brings them back.</summary>
    public const string ScientificNotation =
        "A matrícula veio em notação científica (ex.: 1,23E+10). No Excel, formate a coluna como Texto e exporte de novo.";

    public static DomainError RegistrationInScientificNotation { get; } = new("profile.registration.invalid", ScientificNotation);
}
