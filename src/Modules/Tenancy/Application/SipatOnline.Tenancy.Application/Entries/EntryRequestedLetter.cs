using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>
/// To SIPAT Online, once a company that did not wait for the payment created its password: somebody has to let it in, or
/// not. An answer goes to the buyer. A renewal paid by boleto asks the same as soon as the boleto is issued, in its own words.
/// </summary>
public sealed class EntryRequestedLetter(ISiteOrderStore orders, ISiteMailDesk desk) : ISiteMailWriter
{
    public SiteMailKind Kind => SiteMailKind.EntryRequested;

    public async Task<MailLetter?> WriteAsync(Guid reference, CancellationToken cancellationToken)
    {
        if (await orders.FindAsync(reference, cancellationToken) is not { Entry: EntryStatus.Waiting, CompanyId: not null } order) return null;

        var buyer = order.Buyer;
        var content = new MailContent(
            order.IsRenewal ? $"Renovação de {buyer.Company}: o boleto saiu e espera a liberação." : $"{buyer.Company} criou a senha e espera a liberação.",
            order.IsRenewal ? "Renovação pendente" : "Empresa pendente",
            $"{buyer.Company} espera",
            "a sua liberação.",
            [order.IsRenewal
                ? $"{buyer.Company} pediu outra SIPAT pelo painel e escolheu boleto. A data, o plano e o limite da empresa só mudam quando a operação liberar a entrada, ou quando o pagamento for confirmado."
                : $"{buyer.Company} contratou pelo site e já criou a senha. O portal só abre quando a operação liberar a entrada, ou quando o pagamento for confirmado."])
        {
            Action = new MailAction("Abrir as empresas pendentes", desk.EntriesPage,
                "Liberar a entrada não muda o pagamento: ele continua pendente até o banco confirmar ou a operação mudar."),
            FactsTitle = "Quem está esperando",
            Facts =
            [
                new("Empresa", buyer.Company),
                new("CNPJ", buyer.Cnpj),
                new("Quem comprou", buyer.Name),
                new("E-mail", buyer.Email),
                new("Celular", buyer.Phone),
                new("Plano", OrderWords.Plan(order)),
                new("Valor", OrderWords.Money(order.Value)),
                .. Due(order),
                new("Pedido", order.Number),
            ],
            Closing = ["Para falar com o comprador, é só responder a este e-mail."],
        };
        return new MailLetter(desk.Operation, buyer.Email, buyer.Name,
            $"{(order.IsRenewal ? "Renovação pendente" : "Pendente de liberação")}: {buyer.Company} - {order.Plan}, {OrderWords.Money(order.Value)}", content);
    }

    private static IEnumerable<MailFact> Due(SiteOrder order)
    {
        if (order.Charge?.Boleto is { } boleto) yield return new("Vencimento do boleto", OrderWords.Day(boleto.DueOn));
    }
}
