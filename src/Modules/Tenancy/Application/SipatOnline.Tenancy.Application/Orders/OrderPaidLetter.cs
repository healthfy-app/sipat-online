using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// To the buyer, once the order is paid: the link to create the password. A buyer who already created it on the page gets
/// the welcome instead, and one whose money went back gets nothing.
/// </summary>
public sealed class OrderPaidLetter(ISiteOrderStore orders, ISiteOrderTickets tickets, ISiteMailDesk desk) : ISiteMailWriter
{
    public SiteMailKind Kind => SiteMailKind.OrderPaid;

    public async Task<MailLetter?> WriteAsync(Guid reference, CancellationToken cancellationToken)
    {
        if (await orders.FindAsync(reference, cancellationToken) is not { Status: SiteOrderStatus.Paid } order) return null;

        var company = order.Buyer.Company;
        var content = new MailContent(
            $"Falta um passo: crie a sua senha e o portal da {company} entra no ar.",
            "Pagamento confirmado",
            "Falta um passo:",
            "crie a sua senha.",
            [OrderWords.Greeting(order.Buyer.Name), $"O pagamento do pedido {order.Number} foi confirmado. Crie a sua senha e o portal da {company} entra no ar na hora."])
        {
            Action = new MailAction("Criar a minha senha", desk.OrderPage(tickets.Issue(order.Id)),
                "Este link é só seu: quem o abre cria o acesso de administrador. Não o encaminhe."),
            FactsTitle = "O seu pedido",
            Facts = OrderWords.Summary(order),
            Closing = ["Dúvidas? É só responder a este e-mail."],
        };
        return new MailLetter(order.Buyer.Email, desk.Answers, null, $"Pagamento confirmado: crie o acesso da {company}", content);
    }
}
