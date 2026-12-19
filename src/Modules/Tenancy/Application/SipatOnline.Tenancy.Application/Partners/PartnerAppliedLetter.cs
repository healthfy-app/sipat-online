using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>To SIPAT Online, once someone asked on the site to be a partner: somebody has to approve it, or not.</summary>
public sealed class PartnerAppliedLetter(IPartnerQueries partners, ISiteMailDesk desk, IPortalAddresses addresses) : ISiteMailWriter
{
    public SiteMailKind Kind => SiteMailKind.PartnerApplied;

    public async Task<MailLetter?> WriteAsync(Guid reference, CancellationToken cancellationToken)
    {
        if ((await partners.ListAsync(cancellationToken)).FirstOrDefault(item => item.Id == reference) is not { AwaitingApproval: true } partner ||
            partner.ManagerLogin is not { } email)
        {
            return null;
        }

        var content = new MailContent(
            $"{partner.Name} quer revender a SIPAT Online e espera a aprovação.",
            "Pedido de parceria",
            $"{partner.Name} quer ser",
            "parceiro revendedor.",
            [$"{partner.ManagerName ?? "Alguém"} pediu pelo site para revender a SIPAT Online. O parceiro já tem endereço e gestor, mas fica desligado até a operação aprovar: ninguém entra nele antes disso."])
        {
            Action = new MailAction("Abrir os parceiros", $"{addresses.Operation.TrimEnd('/')}/platform/parceiros",
                "Aprovado, o gestor recebe um e-mail com o endereço do portal dele. Recusado, o pedido sai da lista."),
            FactsTitle = "Quem pediu",
            Facts =
            [
                new("Empresa", partner.Name),
                .. partner.Cnpj is { } cnpj ? [new MailFact("CNPJ", cnpj)] : Array.Empty<MailFact>(),
                new("Gestor", partner.ManagerName ?? "-"),
                new("E-mail", email),
                .. partner.Contact is { } phone ? [new MailFact("Celular", phone)] : Array.Empty<MailFact>(),
                new("Endereço pedido", addresses.Of(partner.Key)),
            ],
            Closing = ["Para falar com quem pediu, é só responder a este e-mail."],
        };
        return new MailLetter(desk.Operation, email, partner.ManagerName, $"Pedido de parceria: {partner.Name}", content);
    }
}
