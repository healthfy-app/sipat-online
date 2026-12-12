using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Domain.Help;

/// <summary>What the help says when it cannot do what was asked. The kind decides the answer the page gets.</summary>
public static class HelpErrors
{
    public static DomainError CompanyRequired { get; } = Forbidden("Entre no portal da sua empresa para pedir ajuda.");
    public static DomainError NotMember { get; } = Forbidden("Você não participa desta empresa.");
    public static DomainError AdministrationAnswers { get; } = Forbidden("A administração responde aos pedidos, e pede suporte à SIPAT Online.");
    public static DomainError AnswerersOnly { get; } = Forbidden("Só a administração da empresa responde aos pedidos de ajuda.");
    public static DomainError SupportIsAdministrators { get; } = Forbidden("Quem pede suporte à SIPAT Online é o administrador da empresa.");
    public static DomainError SupportAskedByAdministration { get; } = Forbidden("O suporte é pedido pela administração da empresa.");
    public static DomainError OperationOnly { get; } = Forbidden("Somente a operação atende ao suporte das empresas.");
    public static DomainError CompanyAnswersThis { get; } = Forbidden("Quem responde a este pedido é a administração da empresa. Para responder por ela, abra a empresa.");

    public static DomainError Unavailable { get; } =
        new("help.unavailable", "Os pedidos de ajuda estão desligados na sua empresa. Fale com a administração.", ErrorKind.Forbidden);

    public static DomainError NotFound { get; } = new("help.not_found", "O pedido não foi encontrado.", ErrorKind.NotFound);
    public static DomainError ArticleNotFound { get; } = new("help.not_found", "A pergunta não foi encontrada.", ErrorKind.NotFound);

    public static DomainError TooManyOfPerson { get; } =
        new("help.too_many", "Você já tem pedidos esperando resposta. Continue a conversa em um deles.", ErrorKind.Conflict);

    public static DomainError TooManyOfCompany { get; } =
        new("help.too_many", "A sua empresa já tem muitos pedidos esperando resposta. Continue a conversa em um deles.", ErrorKind.Conflict);

    public static DomainError TooManyMessages { get; } =
        new("help.too_many", "Esta conversa já tem muitas mensagens. Abra um novo pedido.", ErrorKind.Conflict);

    public static DomainError TooFast { get; } =
        new("help.too_fast", "Muitas mensagens em pouco tempo. Espere um instante e envie de novo.", ErrorKind.TooManyRequests);

    public static DomainError Empty { get; } = new("help.empty", "Escreva antes de enviar.");
    public static DomainError TooLong { get; } = new("help.too_long", $"O texto pode ter até {HelpLimits.MaximumLength} caracteres.");
    public static DomainError QuestionInvalid { get; } = FaqInvalid($"Escreva a pergunta, com até {HelpLimits.QuestionLength} caracteres.");
    public static DomainError AnswerInvalid { get; } = FaqInvalid($"Escreva a resposta, com até {HelpLimits.AnswerLength} caracteres.");
    public static DomainError TooManyArticles { get; } = FaqInvalid($"São até {HelpLimits.MaximumArticles} perguntas. Apague as que não servem mais.");

    private static DomainError Forbidden(string message) => new("help.forbidden", message, ErrorKind.Forbidden);

    private static DomainError FaqInvalid(string message) => new("help.faq.invalid", message);
}
