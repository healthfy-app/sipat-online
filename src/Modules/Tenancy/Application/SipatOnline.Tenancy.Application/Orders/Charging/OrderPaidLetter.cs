using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Orders.Charging;

/// <summary>
/// To the buyer, once the order is paid: the link to create the password. A buyer who already created it on the page gets
/// the welcome instead, and one whose money went back gets nothing. Who came in before paying the boleto hears that it was
/// paid: the bank tells it days later, and nobody is waiting on the page by then. A renewal let in hears the new last day
/// of its company and goes to the address it always had, with the password it already has.
/// </summary>
public sealed class OrderPaidLetter(ISiteOrderStore orders, ISiteOrderTickets tickets, ISiteMailDesk desk, ICompanySettingsStore companies,
    IPortalAddresses addresses) : ISiteMailWriter
{
    public SiteMailKind Kind => SiteMailKind.OrderPaid;

    public async Task<MailLetter?> WriteAsync(Guid reference, CancellationToken cancellationToken)
    {
        return await orders.FindAsync(reference, cancellationToken) switch
        {
            { IsRenewal: true, Payment: OrderPaymentStatus.Paid, IsLetIn: true } order => await RenewedAsync(order, cancellationToken),
            { Status: SiteOrderStatus.Paid, Entry: not EntryStatus.Blocked } order => AskPassword(order),
            { Payment: OrderPaymentStatus.Paid, Entry: not EntryStatus.None } order => Receipt(order),
            _ => null,
        };
    }

    private MailLetter AskPassword(SiteOrder order)
    {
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

    private MailLetter Receipt(SiteOrder order)
    {
        var content = new MailContent(
            $"O pagamento do pedido {order.Number} foi confirmado.",
            "Pagamento confirmado",
            "Recebemos o pagamento",
            $"da {order.Buyer.Company}.",
            [
                OrderWords.Greeting(order.Buyer.Name),
                order.IsLetIn
                    ? $"O pagamento do pedido {order.Number} foi confirmado. A contratação está completa, e você não precisa fazer mais nada."
                    : $"O pagamento do pedido {order.Number} foi confirmado. A entrada da empresa ainda não foi liberada: responda a este e-mail e a gente resolve com você.",
            ])
        {
            FactsTitle = "O seu pedido",
            Facts = OrderWords.Summary(order),
            Closing = ["Dúvidas? É só responder a este e-mail."],
        };
        return new MailLetter(order.Buyer.Email, desk.Answers, null, $"Pagamento confirmado: pedido {order.Number}", content);
    }

    /// <summary>The day comes from the company itself, which the renewal already moved.</summary>
    private async Task<MailLetter> RenewedAsync(SiteOrder order, CancellationToken cancellationToken)
    {
        var company = order.Buyer.Company;
        var until = order.CompanyId is { } id ? (await companies.FindAsync(id, cancellationToken))?.AccessUntil : null;
        var portal = addresses.Of(order.Buyer.Key);
        var content = new MailContent(
            until is { } day ? OrderWords.OpenAgainUntil(day) : $"A SIPAT da {company} está aberta de novo.",
            "Pagamento confirmado",
            $"A SIPAT da {company}",
            "está aberta de novo.",
            [
                OrderWords.Greeting(order.Buyer.Name),
                $"O pagamento do pedido {order.Number} foi confirmado.",
                .. until is { } last ? [OrderWords.OpenAgainUntil(last)] : Array.Empty<string>(),
            ])
        {
            Action = new MailAction("Entrar no portal", portal, "Entre com o seu e-mail e a senha de sempre. Os treinamentos, as pessoas e os relatórios continuam lá."),
            FactsTitle = "O seu pedido",
            Facts = [.. OrderWords.Summary(order).Take(1), new("Endereço", portal), .. OrderWords.Summary(order).Skip(1)],
            Closing = ["Dúvidas? É só responder a este e-mail."],
        };
        return new MailLetter(order.Buyer.Email, desk.Answers, null, $"Pagamento confirmado: a SIPAT da {company} está aberta de novo", content);
    }
}
