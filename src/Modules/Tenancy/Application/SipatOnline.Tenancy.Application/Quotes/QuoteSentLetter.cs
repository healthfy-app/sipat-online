using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Domain.Quotes;

namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>
/// To who asked for the quote by e-mail: the plan, the people, the value and until when it holds, with the button that
/// opens the checkout already filled, and the PDF attached (Rafael Palma, 14/12/2026: who asks by e-mail gets the file there,
/// not in the downloads). It is written to be forwarded to whoever approves the purchase, so it reads whole without the PDF.
/// </summary>
public sealed class QuoteSentLetter(IQuoteRequestStore quotes, ISiteMailDesk desk, IPaymentGateway gateway, IQuoteDocument document) : ISiteMailWriter
{
    public SiteMailKind Kind => SiteMailKind.QuoteSent;

    public async Task<MailLetter?> WriteAsync(Guid reference, CancellationToken cancellationToken)
    {
        if (await quotes.FindAsync(reference, cancellationToken) is not { } request) return null;

        var ways = await gateway.StateAsync(cancellationToken);
        var people = $"até {request.People.ToString("N0", Portuguese.Culture)} pessoas";
        var value = request.Value.ToString("C", Portuguese.Culture);
        var validUntil = request.RequestedAt.ToOffset(Brasilia.Offset).AddDays(QuoteRequestRules.ValidDays).ToString("dd/MM/yyyy", Portuguese.Culture);
        List<MailFact> facts =
        [
            new("Plano", request.Plan.ToString()),
            new("Participantes", people),
            new("Valor", value),
            new("Inclui", $"Uma SIPAT, com {CompanyAccess.Days} dias de acesso à plataforma"),
            new("Pagamento", OrderWords.Ways(ways)),
            new("Número", request.Number),
            new("Validade", $"até {validUntil}"),
        ];
        if (request.Company is { } company) facts.Insert(0, new("Empresa", QuoteRequestRules.IsRepeatable(company) ? company : "sua empresa"));
        // anyone may ask a quote for any address: what reads as a link or a telephone is not repeated under our signature
        var greeting = OrderWords.Greeting(request.Name);
        if (!QuoteRequestRules.IsRepeatable(greeting)) greeting = "Olá.";

        var content = new MailContent(
            $"Plano {request.Plan}, {people}: {value}. Válido até {validUntil}.",
            "Orçamento",
            "O seu orçamento",
            "da SIPAT Online.",
            [greeting, "Este é o orçamento que você pediu no site, com o PDF em anexo, pronto para encaminhar a quem aprova a compra."])
        {
            Action = new MailAction("Contratar este plano", desk.BuyPage(request.Plan.ToString(), request.People),
                "O link abre a contratação com o plano e o número de pessoas já escolhidos."),
            FactsTitle = "O orçamento",
            Facts = facts,
            Closing =
            [
                "O PDF em anexo traz tudo o que o plano inclui e os quatro planos lado a lado.",
                "Dúvidas? É só responder a este e-mail.",
            ],
        };
        return new MailLetter(request.Email, desk.Answers, null, $"Orçamento SIPAT Online: plano {request.Plan}, {people}", content)
        {
            Attachment = new MailAttachment($"Orcamento-SIPAT-Online-{request.Plan}-{request.People}-pessoas.pdf", "application/pdf",
                document.Render(request, ways)),
        };
    }
}
