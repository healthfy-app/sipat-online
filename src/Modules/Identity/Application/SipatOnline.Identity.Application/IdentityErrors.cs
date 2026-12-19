using FluentValidation.Results;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.Team;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application;

/// <summary>Every refusal about the people's accounts: its code, its message and the kind of answer it gets.</summary>
public static class IdentityErrors
{
    public static DomainError CompanyRequired { get; } = new("tenant.context.required", "Não foi possível identificar a empresa.");
    public static DomainError ActorRequired { get; } = new("identity.actor.required", "Não foi possível identificar o administrador.");
    public static DomainError CannotListUsers { get; } = Forbidden("Você não tem permissão para consultar usuários.");
    public static DomainError CannotListParticipants { get; } = Forbidden("Você não tem permissão para consultar participantes.");
    public static DomainError CannotProvision { get; } = Forbidden("Você não tem permissão para cadastrar usuários.");
    public static DomainError CannotChangeUsers { get; } = Forbidden("Você não tem permissão para alterar usuários.");

    /// <summary>What only whoever administrates the whole company does.</summary>
    public static DomainError CompanyAdministratorOnly { get; } = Forbidden("Isso é do administrador da empresa.");

    public static DomainError OnlyOperationAppoints { get; } =
        new("identity.role.assignment_forbidden", "Só a SIPAT Online escolhe os administradores da empresa.", ErrorKind.Forbidden);

    public static DomainError UserNotFound { get; } = new("user.not_found", "O usuário não foi encontrado.", ErrorKind.NotFound);
    public static DomainError CollaboratorNotFound { get; } = new("user.not_found", "O colaborador não foi encontrado.", ErrorKind.NotFound);
    public static DomainError AdministratorNotFound { get; } = new("user.not_found", "O administrador não foi encontrado.", ErrorKind.NotFound);
    public static DomainError OwnAccess { get; } = new("identity.self", "Você não pode mudar o seu próprio acesso.", ErrorKind.Conflict);
    public static DomainError AdministratorAccount { get; } = Forbidden("Só a SIPAT Online muda a conta de um administrador da empresa.");
    public static DomainError CoordinatorAccount { get; } = Forbidden("Quem cuida de um coordenador é o administrador da empresa.");

    /// <summary>The company never stays without an active administrator.</summary>
    public static DomainError LastAdministrator { get; } = new(
        "identity.admin.last",
        "A empresa ficaria sem nenhum administrador ativo. Escolha outro administrador antes.",
        ErrorKind.Conflict);

    public static DomainError AlreadyAdministrator { get; } =
        new("identity.admin.already", "Esta pessoa já é administradora da empresa.", ErrorKind.Conflict);

    public static DomainError Inactive { get; } = new(
        "user.inactive",
        "Esta pessoa está inativa. Reative o acesso antes de torná-la administradora.",
        ErrorKind.Conflict);

    public static DomainError RoleNotGiven { get; } = new("identity.role.assignment_failed", "Não foi possível atribuir o perfil.");
    public static DomainError RoleNotChanged { get; } = new("identity.role.assignment_failed", "Não foi possível alterar o perfil.");

    public static DomainError DuplicateLogin { get; } =
        new("identity.login_identifier.duplicate", "Já existe uma conta com esse login nesta empresa.", ErrorKind.Conflict);

    public static DomainError LoginTooLong { get; } = new("user.login_identifier.invalid", "O login é longo demais.");
    public static DomainError PasswordRequired { get; } = new("identity.password.invalid", "Informe a nova senha.");
    public static DomainError WeakPassword { get; } = new("identity.password.invalid", "A senha não atende aos requisitos de segurança.");

    /// <summary>The link of a forgotten password was used already, is too old, or is not of an account of this company.</summary>
    public static DomainError RecoveryLinkSpent { get; } = new("identity.password.link_spent", "Este link já foi usado ou venceu. Peça outro.");
    public static DomainError CreateFailed { get; } = new("identity.user.create_failed", "Não foi possível criar a conta.");
    public static DomainError UpdateFailed { get; } = new("identity.user.update_failed", "Não foi possível atualizar o usuário.");

    public static DomainError DeletionSize { get; } =
        new("identity.users.deletion_size", $"Escolha de 1 a {DeleteUsers.MaximumDeletion} pessoas para excluir.");

    public static DomainError InvalidParticipantPage { get; } = new(
        "identity.invalid_page",
        $"A paginação deve ter deslocamento não negativo e limite entre 1 e {ListParticipantsRequestValidator.MaximumLimit}.");

    public static DomainError CoordinatorInactive { get; } = new(
        "identity.coordination.refused", "Esta pessoa está sem acesso. Reative antes de delegar.", ErrorKind.Conflict);

    public static DomainError CoordinatorAdministrator { get; } = new(
        "identity.coordination.refused", "Um administrador já alcança a empresa inteira.", ErrorKind.Conflict);

    public static DomainError UnitNotListed { get; } = new("identity.coordination.unit", "A unidade não está na lista da empresa.");
    public static DomainError UnitsRequired { get; } = new("identity.coordination.unit", "Escolha as unidades que elas vão coordenar.");

    public static DomainError DelegationSize { get; } =
        new("identity.coordination.people", $"Escolha de 1 a {DelegateCoordination.MaximumPeople} pessoas.");

    /// <summary>The login's refusals: too many tries of one login, a signup not let in yet, and the rest, which say no more.</summary>
    public static DomainError TooManySignIns { get; } =
        new("identity.signin.attempts", "Espere um minuto e tente de novo.", ErrorKind.TooManyRequests);

    public static DomainError SignupWaiting { get; } = new(
        "identity.signin.waiting",
        "Seu cadastro está aguardando a sua empresa liberar. Tente de novo mais tarde.",
        ErrorKind.Forbidden);

    public static DomainError SignInRefused { get; } = new("identity.signin.refused", "Login ou senha inválidos.", ErrorKind.Unauthorized);

    /// <summary>The company's last open day has passed, told only to whoever got the password right and is not its administrator.</summary>
    public static DomainError CompanyClosed(DateOnly until, string company) =>
        new(CompanyAccess.ClosedCode, CompanyAccess.ClosedMessage(until, company), ErrorKind.Forbidden);

    /// <summary>No session, or one that no longer holds: the account left, stopped, or is not of this door.</summary>
    public static DomainError NotSignedIn { get; } = new("identity.session.none", "Entre de novo para continuar.", ErrorKind.Unauthorized);

    /// <summary>Why someone was left out when units were given to many.</summary>
    public const string KeptWholeCompany = "Já alcança a empresa inteira.";
    public const string KeptWithoutAccess = "Está sem acesso.";
    public const string KeptWithoutUnit = "Está sem unidade.";

    /// <summary>Why someone kept their account when many were taken out.</summary>
    public const string KeptOwnAccount = "É a sua própria conta.";
    public const string KeptAdministrator = "É um administrador da empresa.";
    public const string KeptCoordinator = "É um coordenador.";

    /// <summary>Why someone who was found is not theirs to change.</summary>
    public static DomainError Refusal(CompanyReach reach, CompanyLevel other, bool self) =>
        self
            ? new DomainError("identity.self", reach.WholeCompany
                ? "A sua própria conta é a SIPAT Online que muda."
                : "A sua própria conta é o administrador da empresa que muda.", ErrorKind.Conflict)
            : reach.Level == CompanyLevel.Coordinator
                ? Forbidden(other == CompanyLevel.Coordinator
                    ? "Quem cuida de um coordenador é o administrador da empresa."
                    : "Quem cuida da conta de um administrador é a SIPAT Online.")
                : Forbidden("Só a SIPAT Online muda a conta de um administrador da empresa.");

    /// <summary>The first refusal of the request's own checks, under the code and message the check gave it.</summary>
    public static DomainError Invalid(ValidationResult validation) =>
        new(validation.Errors[0].ErrorCode, validation.Errors[0].ErrorMessage);

    private static DomainError Forbidden(string message) => new("identity.forbidden", message, ErrorKind.Forbidden);
}
