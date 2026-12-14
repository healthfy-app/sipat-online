using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>What the operation's own accounts say when they cannot be seen or created.</summary>
public static class PlatformOperatorErrors
{
    public static DomainError Forbidden { get; } =
        new("identity.platform_operator.forbidden", "Só um superusuário da SIPAT Online cuida dos superusuários.", ErrorKind.Forbidden);

    public static DomainError PasswordRequired { get; } = new("identity.password.invalid", "Informe a senha inicial.");

    public static DomainError DuplicateLogin { get; } =
        new("identity.login_identifier.duplicate", "Já existe um superusuário com esse login.", ErrorKind.Conflict);
}
