using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Domain.Letters;

namespace SipatOnline.Tenancy.Application.Letters;

/// <summary>
/// The e-mail of a letter: the operator's own words in the form every e-mail of SIPAT Online has. To a company that is not
/// a client it also says how a SIPAT on the platform goes, with the way to the site, where its address was found and how
/// to ask for no more. The screen's preview is written here too, so what is seen is what leaves.
/// </summary>
public sealed class OperatorLetter(ICompanyLetterStore letters, ISiteMailDesk desk) : ISiteMailWriter
{
    public SiteMailKind Kind => SiteMailKind.CompanyLetter;

    public async Task<MailLetter?> WriteAsync(Guid reference, CancellationToken cancellationToken) =>
        await letters.FindAsync(reference, cancellationToken) is { } letter ? Write(letter, desk) : null;

    public static MailLetter Write(CompanyLetter letter, ISiteMailDesk desk)
    {
        var lines = letter.Text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var content = letter.IsClient
            ? new MailContent(lines[0], letter.CompanyName, "Um recado da", "SIPAT Online.", lines)
            {
                Closing = ["Ficou com alguma dúvida? É só responder a este e-mail."],
                Why = $"Você recebeu este e-mail porque a {letter.CompanyName} é cliente da SIPAT Online.",
            }
            : new MailContent(lines[0], "Semana Interna de Prevenção de Acidentes", "A SIPAT da sua empresa,", "toda online.", lines)
            {
                Action = new MailAction("Conhecer a SIPAT Online", desk.Site),
                StepsTitle = "Como funciona",
                Steps =
                [
                    new("A empresa escolhe os dias e os assuntos", "Os vídeos e os jogos de segurança e saúde já estão prontos."),
                    new("Cada pessoa participa no seu horário", "Pelo celular ou pelo computador, sem parar a produção."),
                    new("Tudo fica registrado", "Quem participou, quem falta e o certificado de quem concluiu."),
                ],
                Closing = ["Quer ver por dentro? Responda a este e-mail ou chame no WhatsApp."],
                Why = $"Escrevemos para o contato público da {letter.CompanyName}. Se não quiser receber outros e-mails nossos, responda com a palavra SAIR.",
            };
        return new MailLetter(letter.To, desk.Answers, null, letter.Subject, content with { Look = letter.Look });
    }
}
