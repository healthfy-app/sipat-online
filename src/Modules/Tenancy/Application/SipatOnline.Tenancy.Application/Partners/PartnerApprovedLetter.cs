using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>To the partner's manager, once SIPAT Online approved the partner: the address of its portal and where to start. Never the password.</summary>
public sealed class PartnerApprovedLetter(IPartnerQueries partners, ISiteMailDesk desk, IPortalAddresses addresses) : ISiteMailWriter
{
    public SiteMailKind Kind => SiteMailKind.PartnerApproved;

    public async Task<MailLetter?> WriteAsync(Guid reference, CancellationToken cancellationToken)
    {
        if ((await partners.ListAsync(cancellationToken)).FirstOrDefault(item => item.Id == reference) is not { IsActive: true, AwaitingApproval: false } partner ||
            partner.ManagerLogin is not { } email)
        {
            return null;
        }

        var portal = addresses.Of(partner.Key);
        var content = new MailContent(
            $"A {partner.Name} foi aprovada como parceira da SIPAT Online. O portal já está no ar.",
            "Parceria aprovada",
            $"A {partner.Name} agora é",
            "parceira da SIPAT Online.",
            [
                $"Olá, {(partner.ManagerName ?? "tudo bem").Split(' ')[0]}.",
                "O seu pedido foi aprovado. O portal de parceiro tem endereço próprio: é nele que você acompanha as empresas que atende e entra em cada uma para montar os treinamentos.",
            ])
        {
            Action = new MailAction("Entrar no portal de parceiro", portal,
                $"Entre com o seu e-mail ({email}) e a senha que você criou no pedido. Vale guardar o endereço nos favoritos."),
            StepsTitle = "Por onde começar",
            Steps =
            [
                new("Deixe o portal com a sua marca", "Em Identidade visual, envie a logo e escolha as cores da sua empresa."),
                new("Abra a empresa de demonstração", "Uma empresa só sua, sem custo, para mostrar a plataforma a quem você está vendendo."),
                new("Traga as suas empresas", "Cada empresa contratada aparece no painel, pronta para você montar a SIPAT dela."),
            ],
            Closing = ["Precisa de ajuda para começar? É só responder a este e-mail."],
        };
        return new MailLetter(email, desk.Answers, null, $"Parceria aprovada: o portal da {partner.Name} está no ar", content);
    }
}
