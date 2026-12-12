using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Infrastructure.Adapters;

/// <summary>What creating a new company's first administrator says when it cannot.</summary>
public static class InitialAdminErrors
{
    public static DomainError Missing { get; } = new("identity.initial_admin.invalid", "Os dados do administrador inicial são obrigatórios.");
    public static DomainError PasswordInvalid { get; } = new("identity.password.invalid", "A senha não atende aos requisitos de segurança.");
    public static DomainError CreateFailed { get; } = new("identity.initial_admin.create_failed", "Não foi possível criar o administrador inicial.");
    public static DomainError RoleFailed { get; } = new("identity.initial_admin.role_failed", "Não foi possível atribuir o perfil de administrador da empresa.");
    public static DomainError DuplicateLogin { get; } = new("identity.login_identifier.duplicate", "Já existe uma conta com esse login nesta empresa.", ErrorKind.Conflict);
}
