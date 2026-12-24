using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>What the operator's lists of companies and people say when they cannot do what was asked.</summary>
public static class PlatformDirectoryErrors
{
    public const int MaximumStatusBatch = 500;
    public const int MaximumSearchLength = 128;

    public static DomainError CannotSeeCompanies { get; } = Forbidden("companies", "Você não tem permissão para consultar clientes da plataforma.");
    public static DomainError CannotSeeUsers { get; } = Forbidden("users", "Você não tem permissão para consultar usuários de todas as empresas.");
    public static DomainError CannotSeeEmployees { get; } = Forbidden("employees", "Você não tem permissão para consultar colaboradores da empresa.");
    public static DomainError CannotChangeEmployees { get; } = Forbidden("employees_change", "Você não tem permissão para alterar colaboradores da empresa.");

    public static DomainError CannotChangeSignup { get; } = Forbidden("signup", "Você não tem permissão para alterar o cadastro na tela de login da empresa.");
    public static DomainError CannotPlaceUnits { get; } = Forbidden("units", "Você não tem permissão para dizer a cidade de uma unidade.");

    public static DomainError CityInvalid { get; } = new("identity.unit.city_invalid", "Escolha uma cidade da lista.");
    public static DomainError PlaceTextTooLong { get; } = new("identity.unit.place_text_too_long",
        $"O contato pode ter até {PlaceText.ContactLength} caracteres e o endereço até {PlaceText.AddressLength}.");
    public static DomainError UnitNotFound { get; } = new("identity.unit.not_found", "A unidade não foi encontrada.", ErrorKind.NotFound);

    public static DomainError UsersPageInvalid { get; } = Invalid("users_page",
        $"A empresa e o perfil devem ser válidos, a busca pode ter até {MaximumSearchLength} caracteres e a paginação deve ter deslocamento não negativo e limite entre 1 e {PageRequest.MaximumLimit}.");

    public static DomainError EmployeesPageInvalid { get; } = Invalid("employees_page",
        $"A empresa deve ser válida, a busca pode ter até {MaximumSearchLength} caracteres e a paginação deve ter deslocamento não negativo e limite entre 1 e {PageRequest.MaximumLimit}.");

    public static DomainError BatchInvalid { get; } = Invalid("batch", $"Escolha de 1 a {MaximumStatusBatch} participantes de uma empresa válida.");

    public static DomainError ActorRequired { get; } = new("identity.platform_user.actor_required", "Não foi possível identificar o operador.");

    public static DomainError CompanyNotFound { get; } = new("identity.platform_directory.tenant_not_found", "A empresa solicitada não foi encontrada.", ErrorKind.NotFound);

    private static DomainError Forbidden(string what, string message) =>
        new($"identity.platform_directory.{what}_forbidden", message, ErrorKind.Forbidden);

    private static DomainError Invalid(string what, string message) => new($"identity.platform_directory.{what}_invalid", message);
}
