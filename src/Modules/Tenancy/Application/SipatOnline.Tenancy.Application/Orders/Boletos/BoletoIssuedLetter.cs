using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Orders.Boletos;

/// <summary>
/// To the buyer, once a boleto is issued: the line to pay it, when it falls due and how much it is, which is what goes on to
/// whoever pays the company's bills. The link is the buyer's own, and the e-mail says so: it opens the order, with the file
/// and the password to create.
/// </summary>
public sealed class BoletoIssuedLetter(ISiteOrderStore orders, ISiteOrderTickets tickets, ISiteMailDesk desk, TimeProvider clock) : ISiteMailWriter
{
    public SiteMailKind Kind => SiteMailKind.BoletoIssued;

    public async Task<MailLetter?> WriteAsync(Guid reference, CancellationToken cancellationToken)
    {
        if (await orders.FindAsync(reference, cancellationToken) is not { Status: SiteOrderStatus.Pending, Charge: { Boleto: { } boleto } charge } order ||
            charge.Until <= clock.GetUtcNow())
        {
            return null;
        }

        var company = order.Buyer.Company;
        var due = OrderWords.Day(boleto.DueOn);
        var content = new MailContent(
            $"{OrderWords.Money(order.Value)}, com vencimento em {due}. A linha digitável está neste e-mail.",
            "Boleto emitido",
            $"O boleto da {company}",
            $"vence em {due}.",
            [
                OrderWords.Greeting(order.Buyer.Name),
                $"O boleto do pedido {order.Number} está pronto. Para pagar, copie a linha digitável no aplicativo do banco: {boleto.Text}",
            ])
        {
            Action = new MailAction("Abrir o meu pedido", desk.OrderPage(tickets.Issue(order.Id)),
                $"Ali você baixa o PDF{(order.CompanyId is null ? " e cria a sua senha, sem esperar o pagamento" : string.Empty)}. Este link é só seu: " +
                "para o financeiro, mande a linha digitável ou o PDF."),
            FactsTitle = "O boleto",
            Facts =
            [
                new("Linha digitável", boleto.Text),
                new("Vencimento", due),
                new("Valor", OrderWords.Money(order.Value)),
                new("Empresa", company),
                new("Plano", OrderWords.Plan(order)),
                new("Pedido", order.Number),
            ],
            Closing = ["O banco confirma o pagamento em até 3 dias úteis, e a gente avisa por aqui.", "Dúvidas? É só responder a este e-mail."],
        };
        return new MailLetter(order.Buyer.Email, desk.Answers, null, $"Boleto da SIPAT da {company}: vence em {due}", content);
    }
}
