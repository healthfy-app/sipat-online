using System.Globalization;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>
/// To who asked for the quote by e-mail: the plan, the people, the value and until when it holds, with the button that
/// opens the checkout already filled. It is written to be forwarded to whoever approves the purchase, so it reads whole
/// without the PDF, which stays in the downloads of the device that asked. It replaces the draft the site used to open in
/// the visitor's own mail program, which could only be plain text and promised an attachment it could not attach.
/// </summary>
public sealed class QuoteSentLetter(IQuoteRequestStore quotes, ISiteMailDesk desk, IPaymentGateway gateway) : ISiteMailWriter
{
    private static readonly CultureInfo Brazil = CultureInfo.GetCultureInfo("pt-BR");

    public SiteMailKind Kind => SiteMailKind.QuoteSent;

    public async Task<MailLetter?> WriteAsync(Guid reference, CancellationToken cancellationToken)
    {
        if (await quotes.FindAsync(reference, cancellationToken) is not { } request) return null;

        var people = $"até {request.People.ToString("N0", Brazil)} pessoas";
        var value = request.Value.ToString("C", Brazil);
        var validUntil = request.RequestedAt.ToOffset(desk.ClockOffset).AddDays(QuoteRequestRules.ValidDays).ToString("dd/MM/yyyy", Brazil);
        List<MailFact> facts =
        [
            new("Plano", request.Plan.ToString()),
            new("Participantes", people),
            new("Valor", value),
            new("Inclui", "Uma SIPAT, com 30 dias de acesso à plataforma"),
            new("Pagamento", OrderWords.Ways(await gateway.StateAsync(cancellationToken))),
            new("Número", request.Number),
            new("Validade", $"até {validUntil}"),
        ];
        if (request.Company is { } company) facts.Insert(0, new("Empresa", company));

        var content = new MailContent(
            $"Plano {request.Plan}, {people}: {value}. Válido até {validUntil}.",
            "Orçamento",
            "O seu orçamento",
            "da SIPAT Online.",
            [OrderWords.Greeting(request.Name), "Este é o orçamento que você pediu no site, pronto para encaminhar a quem aprova a compra."])
        {
            Action = new MailAction("Contratar este plano", desk.BuyPage(request.Plan.ToString(), request.People),
                "O link abre a contratação com o plano e o número de pessoas já escolhidos."),
            FactsTitle = "O orçamento",
            Facts = facts,
            Closing =
            [
                "O PDF, com tudo o que o plano inclui e os quatro planos lado a lado, ficou nos downloads do aparelho em que você fez o pedido.",
                "Dúvidas? É só responder a este e-mail.",
            ],
        };
        return new MailLetter(request.Email, desk.Answers, null, $"Orçamento SIPAT Online: plano {request.Plan}, {people}", content);
    }
}
