using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Domain.Quotes;

namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>
/// To SIPAT Online, for each quote made on the site, as the commercial side reads it: "Fulano, da empresa tal, pediu
/// orçamento para tantas pessoas, no dia tal, hora tal" (Rafael Palma, 11/12/2026). An answer goes to who asked.
/// </summary>
public sealed class QuoteRequestedLetter(IQuoteRequestStore quotes, ISiteMailDesk desk) : ISiteMailWriter
{
    public SiteMailKind Kind => SiteMailKind.QuoteRequested;

    public async Task<MailLetter?> WriteAsync(Guid reference, CancellationToken cancellationToken)
    {
        if (await quotes.FindAsync(reference, cancellationToken) is not { } request) return null;

        var at = request.RequestedAt.ToOffset(desk.ClockOffset);
        var people = request.People.ToString("N0", Portuguese.Culture);
        var from = request.Company is { } company ? $"{request.Name}, da empresa {company}," : request.Name;
        var content = new MailContent(
            $"{request.Name} pediu um orçamento do plano {request.Plan} para até {people} pessoas.",
            "Pedido de orçamento",
            $"{request.Name} pediu",
            "um orçamento.",
            [$"{from} pediu um orçamento no site em {at.ToString("dd/MM/yyyy", Portuguese.Culture)}, às {at.ToString("HH:mm", Portuguese.Culture)} (horário de Brasília)."])
        {
            FactsTitle = "Dados do orçamento",
            Facts =
            [
                new("Nome", request.Name),
                new("E-mail", request.Email),
                new("Empresa", request.Company ?? "não informada"),
                new("CNPJ", request.Cnpj ?? "não informado"),
                new("Plano", $"{request.Plan}, até {people} pessoas"),
                new("Valor", request.Value.ToString("C", Portuguese.Culture)),
                new("Número", request.Number),
                new("Como saiu", request.Delivery switch
                {
                    "email" => "pediu para enviar por e-mail",
                    QuoteRequestRules.HeldDelivery => "pediu por e-mail, mas o e-mail não saiu (limite de envios): envie o orçamento a essa pessoa",
                    _ => "baixou o PDF",
                }),
                new("Onde", request.Origin == "compra" ? "na tela de compra" : "nos planos da página inicial"),
            ],
            Closing = ["Para responder, é só responder a este e-mail: a resposta vai para quem pediu."],
        };
        var subject = $"Pedido de orçamento: {request.Name}{(request.Company is { } named ? $" ({named})" : string.Empty)} - {request.Plan}, até {people} pessoas";
        return new MailLetter(desk.Operation, request.Email, request.Name, subject, content);
    }
}
