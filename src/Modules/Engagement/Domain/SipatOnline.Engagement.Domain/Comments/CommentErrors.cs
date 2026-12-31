using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Engagement.Domain.Comments;

/// <summary>What the comments say when they cannot do what was asked. The kind decides the answer the page gets.</summary>
public static class CommentErrors
{
    public static DomainError SignInAgain { get; } = Forbidden("Entre de novo para ver os comentários.");
    public static DomainError NotMember { get; } = Forbidden("Você não participa dos comentários desta empresa.");
    public static DomainError ModeratorsOnly { get; } = Forbidden("Só a administração da empresa modera os comentários.");
    public static DomainError AuthorOrModeration { get; } = Forbidden("Só quem escreveu ou a moderação remove o comentário.");
    public static DomainError OwnReport { get; } = Forbidden("O comentário é seu: apague em vez de denunciar.");
    public static DomainError OwnKeep { get; } = Forbidden("A denúncia é sobre um comentário seu: outra pessoa da moderação ou a operação decide.");
    public static DomainError OperationReleases { get; } = Forbidden("Somente a operação encerra a preservação.");
    public static DomainError OperationOnly { get; } = Forbidden("Acesso restrito à operação.");
    public static DomainError MuteSelf { get; } = Forbidden("Você não pode silenciar a si mesmo.");
    public static DomainError AdministratorSwitches { get; } = Forbidden("Só o administrador liga e desliga os comentários.");
    public static DomainError AdministratorReadsLikes { get; } = Forbidden("Só o administrador vê as curtidas da empresa.");

    public static DomainError Unavailable { get; } = new("comments.unavailable", "Os comentários estão desligados nesta empresa.", ErrorKind.Forbidden);

    public static DomainError Muted { get; } =
        new("comments.muted", "Você pode ler os comentários, mas não pode escrever. Fale com a administração da sua empresa.", ErrorKind.Forbidden);

    public static DomainError NoVideo { get; } = NotFound("O vídeo não foi encontrado ou não está disponível para você.");
    public static DomainError NoComment { get; } = NotFound("O comentário não foi encontrado.");
    public static DomainError NoCompanies { get; } = NotFound("Página não encontrada.");
    public static DomainError NoParent { get; } = NotFound("O comentário que você respondeu não está mais aqui.");
    public static DomainError NoPerson { get; } = NotFound("A pessoa não foi encontrada nesta empresa.");
    public static DomainError LikeFirst { get; } = NotFound("Curta o vídeo antes de comentar a curtida.");

    public static DomainError TooFast { get; } =
        new("comments.too_fast", "Muitos comentários em pouco tempo. Espere um instante e publique de novo.", ErrorKind.TooManyRequests);

    public static DomainError BlockedWord { get; } =
        new("comments.word.blocked", "O comentário tem uma palavra que não é permitida. Reescreva e publique de novo.", ErrorKind.Unprocessable);

    public static DomainError TooLong { get; } = new("comments.too_long", $"O comentário pode ter até {CommentLimits.MaximumLength} caracteres.");
    public static DomainError Empty { get; } = new("comments.empty", "Escreva o comentário antes de publicar.");
    public static DomainError EmptyFeedback { get; } = new("comments.empty", "Escreva o comentário antes de enviar.");

    /// <summary>A comment refused for what it carries (endless lines, a wall of emoji, a link), saying why.</summary>
    public static DomainError Unsafe(TextRefusal why) => Refused(why, "Por segurança, os comentários não aceitam links nem e-mails. Escreva sem o endereço.");

    /// <summary>The same of the feedback of a like, which is one comment only.</summary>
    public static DomainError UnsafeFeedback(TextRefusal why) => Refused(why, "Por segurança, o comentário não aceita links nem e-mails. Escreva sem o endereço.");

    private static DomainError Refused(TextRefusal why, string address) => new("comments.unsafe", why switch
    {
        TextRefusal.TooManyLines => $"O texto tem linhas demais (até {TextGuard.MaximumLines}).",
        TextRefusal.TooManySymbols => $"O texto tem emojis demais (até {TextGuard.MaximumSymbols}).",
        _ => address
    }, ErrorKind.Unprocessable);

    private static DomainError Forbidden(string message) => new("comments.forbidden", message, ErrorKind.Forbidden);

    private static DomainError NotFound(string message) => new("comments.not_found", message, ErrorKind.NotFound);
}
