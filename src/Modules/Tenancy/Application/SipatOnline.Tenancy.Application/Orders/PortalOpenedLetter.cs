using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// The welcome: to the buyer, once the company's portal exists and is open. It is the e-mail people keep, so it carries the
/// address, the user, where to start and what was bought, and never the password. A company let in before it paid reads here
/// that the boleto still waits. The day the company is open until comes from the company itself, which is there by now.
/// A renewal let in before it paid hears only that its company is open again; once paid, the receipt says it.
/// </summary>
public sealed class PortalOpenedLetter(ISiteOrderStore orders, ISiteMailDesk desk, IPortalAddresses addresses, ICompanySettingsStore companies) : ISiteMailWriter
{
    public SiteMailKind Kind => SiteMailKind.PortalOpened;

    public async Task<MailLetter?> WriteAsync(Guid reference, CancellationToken cancellationToken)
    {
        if (await orders.FindAsync(reference, cancellationToken) is not { IsLetIn: true } order ||
            order is not ({ Status: SiteOrderStatus.Active } or { Status: SiteOrderStatus.Pending, CompanyId: not null }))
        {
            return null;
        }

        var company = order.Buyer.Company;
        var until = order.CompanyId is { } id ? (await companies.FindAsync(id, cancellationToken))?.AccessUntil : null;
        var portal = addresses.Of(order.Buyer.Key);
        if (order.IsRenewal) return order.Payment == OrderPaymentStatus.Paid ? null : Reopened(order, until, portal);
        var content = new MailContent(
            $"O endereço, o seu usuário e os primeiros passos da SIPAT da {company}.",
            "Boas-vindas à SIPAT Online",
            $"O portal da {company}",
            "está no ar.",
            [
                OrderWords.Greeting(order.Buyer.Name),
                "A SIPAT da sua empresa já tem endereço próprio. É nele que você monta a programação, cadastra as pessoas e acompanha quem assistiu.",
                .. until is { } day ? [OrderWords.OpenUntil(day)] : Array.Empty<string>(),
            ])
        {
            Action = new MailAction("Entrar no portal", portal,
                $"Entre com o seu e-mail ({order.Buyer.Email}) e a senha que você criou. O endereço é só da sua empresa: vale guardar nos favoritos."),
            StepsTitle = "Por onde começar",
            Steps =
            [
                new("Monte a programação", "Escolha o treinamento e as datas da sua SIPAT. Cada dia tem os seus vídeos e jogos."),
                new("Cadastre as pessoas", "Pela planilha do RH, ou abra o autocadastro pelo link da empresa."),
                new("Divulgue o endereço", "O portal traz o cartaz com QR Code, pronto para imprimir e colar no mural."),
                new("Acompanhe", "Veja quem assistiu, quando e em qual dia. O certificado em PDF sai para cada pessoa que conclui."),
            ],
            FactsTitle = "O que você contratou",
            Facts = [.. OrderWords.Summary(order).Take(1), new("Endereço", portal), .. OrderWords.Summary(order).Skip(1), .. Owed(order)],
            Closing = ["Precisa de ajuda para começar? É só responder a este e-mail."],
        };
        return new MailLetter(order.Buyer.Email, desk.Answers, null, $"Boas-vindas à SIPAT Online: o portal da {company} está no ar", content);
    }

    /// <summary>A company that already had its portal: no first steps, the new last day and the boleto that still waits.</summary>
    private MailLetter Reopened(SiteOrder order, DateOnly? until, string portal)
    {
        var company = order.Buyer.Company;
        var content = new MailContent(
            until is { } day ? OrderWords.OpenAgainUntil(day) : $"A SIPAT da {company} está aberta de novo.",
            "Outra SIPAT",
            $"A SIPAT da {company}",
            "está aberta de novo.",
            [OrderWords.Greeting(order.Buyer.Name), .. until is { } last ? [OrderWords.OpenAgainUntil(last)] : Array.Empty<string>()])
        {
            Action = new MailAction("Entrar no portal", portal, "Entre com o seu e-mail e a senha de sempre. Os treinamentos, as pessoas e os relatórios continuam lá."),
            FactsTitle = "O seu pedido",
            Facts = [.. OrderWords.Summary(order).Take(1), new("Endereço", portal), .. OrderWords.Summary(order).Skip(1), .. Owed(order)],
            Closing = ["Dúvidas? É só responder a este e-mail."],
        };
        return new MailLetter(order.Buyer.Email, desk.Answers, null, $"A SIPAT da {company} está aberta de novo", content);
    }

    private static IEnumerable<MailFact> Owed(SiteOrder order)
    {
        if (order is { Payment: OrderPaymentStatus.Pending, Charge.Boleto: { } boleto })
            yield return new("Pagamento", $"Boleto com vencimento em {OrderWords.Day(boleto.DueOn)}, ainda não confirmado pelo banco");
    }
}
