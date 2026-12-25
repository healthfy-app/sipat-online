using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Engagement.Domain.Chat;

/// <summary>What the chat says when it cannot do what was asked. The kind decides the answer the page gets.</summary>
public static class ChatErrors
{
    public static DomainError Unavailable { get; } = new("chat.unavailable", "O chat não está disponível.", ErrorKind.Forbidden);
    public static DomainError CompanyOff { get; } = new("chat.unavailable", "O chat não está disponível para esta empresa.", ErrorKind.Forbidden);

    public static DomainError NotMember { get; } = Forbidden("Você não participa do chat desta empresa.");
    public static DomainError ModeratorsOnly { get; } = Forbidden("Só a administração da empresa modera o chat.");
    public static DomainError AuthorOrModeration { get; } = Forbidden("Só quem escreveu ou a moderação remove a mensagem.");
    public static DomainError OwnReport { get; } = Forbidden("A mensagem é sua: apague em vez de denunciar.");
    public static DomainError OwnKeep { get; } = Forbidden("A denúncia é sobre uma mensagem sua: outra pessoa da moderação ou a operação decide.");
    public static DomainError MuteSelf { get; } = Forbidden("Você não pode silenciar a si mesmo.");
    public static DomainError AuditOfAdministrator { get; } = Forbidden("A auditoria do chat é do administrador da empresa.");
    public static DomainError OperationSwitches { get; } = Forbidden("Somente a operação decide onde o chat fica ligado.");
    public static DomainError OperationWords { get; } = Forbidden("Somente a operação cuida das palavras bloqueadas.");
    public static DomainError NoCompanies { get; } = Forbidden("O chat das empresas é da operação e do parceiro delas.");
    public static DomainError OperationExports { get; } = Forbidden("Somente a operação exporta o chat.");
    public static DomainError OperationSeesExports { get; } = Forbidden("Somente a operação vê as exportações.");
    public static DomainError OperationReleases { get; } = Forbidden("Somente a operação encerra a preservação.");

    public static DomainError Muted { get; } =
        new("chat.muted", "Você pode ler o chat, mas não pode escrever nele. Fale com a administração da sua empresa.", ErrorKind.Forbidden);

    public static DomainError NoMessage { get; } = NotFound("A mensagem não foi encontrada.");
    public static DomainError NoGroup { get; } = NotFound("O grupo não foi encontrado.");
    public static DomainError NoReport { get; } = NotFound("A denúncia não foi encontrada.");
    public static DomainError NoPerson { get; } = NotFound("A pessoa não foi encontrada nesta empresa.");
    public static DomainError NoCompany { get; } = NotFound("A empresa não foi encontrada.");
    public static DomainError NoUnit { get; } = NotFound("A unidade não foi encontrada.");

    public static DomainError NoticeRequired { get; } = new("chat.notice.required", "Leia e confirme o aviso do chat antes de escrever.", ErrorKind.Conflict);

    public static DomainError TooFast { get; } =
        new("chat.too_fast", "Muitas mensagens em pouco tempo. Espere um instante e envie de novo.", ErrorKind.TooManyRequests);

    public static DomainError WordBlocked { get; } =
        new("chat.word.blocked", "A mensagem tem uma palavra que não é permitida no chat. Reescreva e envie de novo.", ErrorKind.Unprocessable);

    public static DomainError TooLong { get; } = new("chat.message.too_long", $"A mensagem pode ter até {ChatLimits.MaximumLength} caracteres.");
    public static DomainError Empty { get; } = new("chat.message.empty", "Escreva a mensagem antes de enviar.");
    public static DomainError WordInvalid { get; } = new("chat.word.invalid", $"Escreva palavras de {ChatLimits.WordKeyLength} a {ChatLimits.WordLength} letras.");
    public static DomainError TooManyWords { get; } = new("chat.word.too_many", $"A lista aceita até {ChatLimits.MaximumWords} palavras.");

    public static DomainError Requester { get; } = new("chat.export.requester", "Diga quem da empresa pediu a exportação.");
    public static DomainError ExportReason { get; } = new("chat.export.reason", $"Diga o motivo da exportação (de {ChatLimits.ExportReasonMinimum} a {ChatLimits.ExportReasonMaximum} letras).");
    public static DomainError PeriodBackwards { get; } = new("chat.export.period", "A data final vem antes da inicial.");
    public static DomainError PeriodTooLong { get; } = new("chat.export.period", "Exporte até um ano por vez.");
    public static DomainError NothingToExport { get; } = new("chat.export.empty", "Não há mensagens nesse período.");

    /// <summary>The text refused for what it carries (endless lines, a wall of emoji, a link), saying why.</summary>
    public static DomainError Unsafe(TextRefusal why) => new("chat.message.unsafe", why switch
    {
        TextRefusal.TooManyLines => $"O texto tem linhas demais (até {TextGuard.MaximumLines}).",
        TextRefusal.TooManySymbols => $"O texto tem emojis demais (até {TextGuard.MaximumSymbols}).",
        _ => "Por segurança, o chat não aceita links nem e-mails. Escreva sem o endereço."
    });

    public static DomainError PlanRequired(string plan) =>
        new("chat.plan.required", $"O chat faz parte do plano {plan}. Mude o plano da empresa antes de ligar.", ErrorKind.Conflict);

    public static DomainError TooMuchToExport(int count) =>
        new("chat.export.too_many", $"São {count} mensagens; escolha um período com até {ChatLimits.MaximumExport}.");

    private static DomainError Forbidden(string message) => new("chat.forbidden", message, ErrorKind.Forbidden);

    private static DomainError NotFound(string message) => new("chat.not_found", message, ErrorKind.NotFound);
}
