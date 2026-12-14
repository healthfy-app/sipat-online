using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>What the administration of the links and of the door of the login page is told when it cannot have what it asked.</summary>
public static class SignupLinkErrors
{
    public static DomainError NotYourUnit { get; } = new("signup.link.unit", "Escolha uma unidade que você coordena.");
    public static DomainError UnknownUnit { get; } = new("signup.link.unit", "A unidade não está na lista da empresa.");
    public static DomainError AdministratorOnly { get; } =
        new("signup.forbidden", "Entrar na hora e a lista do RH são do administrador da empresa.", ErrorKind.Forbidden);
    public static DomainError DoorOfTheOperation { get; } =
        new("signup.forbidden", "Quem muda o cadastro pela tela de login é a SIPAT Online.", ErrorKind.Forbidden);
    public static DomainError Name { get; } = new("signup.link.name", $"Dê um nome ao link, de até {SignupLinkLimits.MaximumNameLength} caracteres.");
    public static DomainError Places { get; } = new("signup.link.places", $"O link pode ter de 1 a {SignupLinkLimits.MaximumPlaces:N0} vagas.");
    public static DomainError Expires { get; } = new("signup.link.expires", "Escolha uma data de hoje até um ano à frente.");
    public static DomainError Sector { get; } = new("signup.link.sector", "O setor não é desta unidade.");
    public static DomainError Fields { get; } = new("signup.link.fields", "Escolha o que pedir no cadastro.");
    public static DomainError RosterNeedsLogin { get; } =
        new("signup.link.fields", "Para conferir pela lista do RH, o login (matrícula) precisa ser obrigatório.");
    public static DomainError TooMany { get; } =
        new("signup.link.too_many", $"A empresa pode ter até {SignupLinkLimits.MaximumLinks} links. Exclua um antigo para criar outro.");
    public static DomainError KeyInvalid { get; } = new("signup.key.invalid",
        $"A chave precisa ter de {SignupKey.MinimumLength} a {SignupKey.MaximumLength} letras (sem acento) e números. Pode usar traço.");
    public static DomainError KeyTaken { get; } = new("signup.key.taken", "Essa chave já está em uso. Escolha outra.");
    public static DomainError NotFound { get; } = new("signup.link.not_found", "O link não foi encontrado.", ErrorKind.NotFound);
}
