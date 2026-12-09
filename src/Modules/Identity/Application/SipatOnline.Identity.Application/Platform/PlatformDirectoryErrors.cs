using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>What the operator's lists of companies and people say when they cannot do what was asked.</summary>
public static class PlatformDirectoryErrors
{
    public const int MaximumPageSize = 100;
    public const int MaximumStatusBatch = 500;
    public const int MaximumSearchLength = 128;

    public static DomainError CannotSeeCompanies { get; } = Forbidden("Você não tem permissão para consultar clientes da plataforma.");
    public static DomainError CannotSeeUsers { get; } = Forbidden("Você não tem permissão para consultar usuários de todas as empresas.");
    public static DomainError CannotSeeEmployees { get; } = Forbidden("Você não tem permissão para consultar colaboradores da empresa.");
    public static DomainError CannotChangeEmployees { get; } = Forbidden("Você não tem permissão para alterar colaboradores da empresa.");

    public static DomainError UsersPageInvalid { get; } = Invalid(
        $"A empresa e o perfil devem ser válidos, a busca pode ter até {MaximumSearchLength} caracteres e a paginação deve ter deslocamento não negativo e limite entre 1 e {MaximumPageSize}.");

    public static DomainError EmployeesPageInvalid { get; } = Invalid(
        $"A empresa deve ser válida, a busca pode ter até {MaximumSearchLength} caracteres e a paginação deve ter deslocamento não negativo e limite entre 1 e {MaximumPageSize}.");

    public static DomainError BatchInvalid { get; } = Invalid($"Escolha de 1 a {MaximumStatusBatch} participantes de uma empresa válida.");

    public static DomainError ActorRequired { get; } = new("identity.platform_user.actor_required", "Não foi possível identificar o operador.");

    public static DomainError CompanyNotFound { get; } = new("identity.platform_directory.tenant_not_found", "A empresa solicitada não foi encontrada.", ErrorKind.NotFound);

    private static DomainError Forbidden(string message) => new("identity.platform_directory.forbidden", message, ErrorKind.Forbidden);

    private static DomainError Invalid(string message) => new("identity.platform_directory.pagination_invalid", message);
}
