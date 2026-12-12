using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// The welcome: to the buyer, once the company's portal exists. It is the e-mail people keep, so it carries the address, the
/// user, where to start and what was bought, and never the password.
/// </summary>
public sealed class PortalOpenedLetter(ISiteOrderStore orders, ISiteMailDesk desk, IPortalAddresses addresses) : ISiteMailWriter
{
    public SiteMailKind Kind => SiteMailKind.PortalOpened;

    public async Task<MailLetter?> WriteAsync(Guid reference, CancellationToken cancellationToken)
    {
        if (await orders.FindAsync(reference, cancellationToken) is not { Status: SiteOrderStatus.Active } order) return null;

        var company = order.Buyer.Company;
        var portal = addresses.Of(order.Buyer.Key);
        var content = new MailContent(
            $"O endereço, o seu usuário e os primeiros passos da SIPAT da {company}.",
            "Boas-vindas à SIPAT Online",
            $"O portal da {company}",
            "está no ar.",
            [
                OrderWords.Greeting(order.Buyer.Name),
                "A SIPAT da sua empresa já tem endereço próprio. É nele que você monta a programação, cadastra as pessoas e acompanha quem assistiu.",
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
            Facts = [.. OrderWords.Summary(order).Take(1), new("Endereço", portal), .. OrderWords.Summary(order).Skip(1)],
            Closing = ["Precisa de ajuda para começar? É só responder a este e-mail."],
        };
        return new MailLetter(order.Buyer.Email, desk.Answers, null, $"Boas-vindas à SIPAT Online: o portal da {company} está no ar", content);
    }
}
