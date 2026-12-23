using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Users;

/// <summary>What the operation's account creation says when it cannot create the account.</summary>
public static class PlatformUserErrors
{
    public static DomainError Forbidden { get; } =
        new("identity.platform_user.forbidden", "Você não tem permissão para cadastrar usuários entre empresas.", ErrorKind.Forbidden);

    public static DomainError ActorRequired { get; } =
        new("identity.platform_user.actor_required", "Não foi possível identificar o operador da plataforma.");

    public static DomainError CompanyNotFound { get; } =
        new("platform.user.tenant_not_found", "A empresa selecionada não foi encontrada.", ErrorKind.NotFound);

    public static DomainError CompanyInactive { get; } =
        new("platform.user.tenant_inactive", "Não é possível cadastrar usuários em uma empresa inativa.", ErrorKind.Conflict);

    /// <summary>A refusal of the request's own checks, under the code and message the check gave it.</summary>
    public static DomainError Refused(string code, string message) => new(code, message);
}
