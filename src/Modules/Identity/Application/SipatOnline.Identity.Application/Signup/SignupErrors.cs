using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>Why a signup is refused. The codes and texts are the ones the signup page knows.</summary>
public static class SignupErrors
{
    public static DomainError UnknownLink { get; } = new("signup.link.unknown",
        "Não encontramos esta chave de acesso. Confira o link ou peça um novo a quem enviou.", ErrorKind.NotFound);

    public static DomainError LinkClosed { get; } = new("signup.link.closed",
        "Este link de cadastro foi encerrado pela empresa. Peça um novo a quem enviou.", ErrorKind.Gone);

    public static DomainError LinkExpired { get; } = new("signup.link.expired",
        "O prazo deste link de cadastro terminou. Peça um novo a quem enviou.", ErrorKind.Gone);

    public static DomainError LinkFull { get; } = new("signup.link.full",
        "As vagas deste link de cadastro acabaram. Peça um novo a quem enviou.", ErrorKind.Conflict);

    public static DomainError DoorClosed { get; } = new("signup.door.closed",
        "A empresa não está recebendo cadastros pela tela de login. Peça o link de cadastro ao RH.", ErrorKind.Gone);

    public static DomainError DoorFull { get; } = new("signup.door.full",
        "Muita gente já pediu o cadastro e espera a empresa liberar. Tente mais tarde ou fale com o RH.", ErrorKind.Conflict);

    public static DomainError PersonExists { get; } = new("signup.person.exists",
        "Já existe um acesso com esse login. Confira o número. Se for o seu, entre com a sua senha ou fale com o RH.", ErrorKind.Conflict);

    public static DomainError Waiting { get; } = new("signup.person.waiting",
        "Já existe um pedido com esse login esperando a empresa liberar.", ErrorKind.Conflict);

    public static DomainError NotOnRoster { get; } = new("signup.roster.unknown",
        "Não encontramos você na lista da empresa. Confira o nome e o login, ou fale com o RH.", ErrorKind.Forbidden);

    public static DomainError TooMany { get; } = new("signup.too_many",
        "Muitas tentativas. Espere um minuto e tente de novo.", ErrorKind.TooManyRequests);

    public static DomainError Busy { get; } = new("signup.busy",
        "Muita gente se cadastrando agora. Tente de novo em instantes.", ErrorKind.TooManyRequests);

    public static DomainError ReceiptInvalid { get; } = new("signup.receipt.invalid", "Recarregue a página e tente de novo.");

    /// <summary>Nobody reads it: the waiting screen asks by its receipt, and starts over when it is of nobody.</summary>
    public static DomainError ReceiptUnknown { get; } = new("signup.receipt.not_found",
        "Não encontramos esse pedido de cadastro.", ErrorKind.NotFound);

    /// <summary>Nobody sees these two: the device gets the answer of the send that got in, and another login is drawn.</summary>
    public static DomainError ReceiptTaken { get; } = new("signup.receipt.taken", "Esse pedido de cadastro já foi recebido.", ErrorKind.Conflict);

    public static DomainError LoginTaken { get; } = new("signup.login.taken", "Esse login acabou de ser usado por outra pessoa.", ErrorKind.Conflict);

    public static DomainError Failed { get; } = new("signup.failed", "Não foi possível concluir. Tente de novo.");

    public static DomainError NameInvalid { get; } = Invalid("name", "Escreva o seu nome completo, só com letras.");

    public static DomainError LoginInvalid { get; } = Invalid("registration", "O login informado não é válido.");

    public static DomainError LoginMissing { get; } = Invalid("registration", "Escreva o seu login.");

    public static DomainError EmailInvalid { get; } = Invalid("email", "O e-mail informado não é válido.");

    public static DomainError EmailMissing { get; } = Invalid("email", "Escreva o seu e-mail.");

    public static DomainError PhoneMissing { get; } = Invalid("phone", "Escreva o seu telefone com DDD.");

    public static DomainError PictureUnreadable { get; } = Invalid("picture", "Não foi possível ler a foto. Escolha outra.");

    public static DomainError PictureMissing { get; } = Invalid("picture", "Tire ou escolha uma foto.");

    public static DomainError UnitMissing { get; } = Invalid("unit", "Escolha a sua unidade.");

    public static DomainError SectorMissing { get; } = Invalid("sector", "Escolha o seu setor.");

    /// <summary>The phone as written cannot be one; the text says why.</summary>
    public static DomainError PhoneInvalid(string message) => Invalid("phone", message);

    public static DomainError PasswordTooShort { get; } = Invalid("password", $"A senha precisa de pelo menos {SignupPassword.MinimumLength} caracteres.");

    public static DomainError PasswordTooLong { get; } = Invalid("password", $"A senha pode ter até {SignupPassword.MaximumLength} caracteres.");

    public static DomainError PasswordIsTheLogin { get; } = Invalid("password", "A senha não pode ser igual ao login.");

    private static DomainError Invalid(string field, string message) => new($"signup.{field}.invalid", message);
}
