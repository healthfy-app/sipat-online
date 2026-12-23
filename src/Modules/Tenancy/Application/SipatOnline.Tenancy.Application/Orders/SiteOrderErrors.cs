using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>What the site answers when an order cannot go on.</summary>
public static class SiteOrderErrors
{
    public static DomainError PaymentsOff { get; } =
        new("order.payments.off", "O pagamento on-line ainda não está ligado. Peça o orçamento em PDF ou fale com a gente no WhatsApp.", ErrorKind.Unavailable);

    public static DomainError GatewayDown { get; } =
        new("order.gateway.down", "O serviço de pagamento não respondeu. Tente de novo em instantes ou fale com a gente no WhatsApp.", ErrorKind.Unavailable);

    /// <summary>The gateway is looking at a card for this order: another charge might make the buyer pay twice.</summary>
    public static DomainError CardChecking { get; } =
        new("order.card.checking", "O seu cartão está em análise. A resposta chega em alguns minutos, aqui e por e-mail; até lá, não faça outro pagamento.", ErrorKind.Conflict);

    public static DomainError Invalid { get; } = new("order.invalid", "Não foi possível registrar este pedido. Recarregue a página e tente de novo.");

    public static DomainError PriceChanged { get; } =
        new("order.price.changed", "O preço mudou desde que você abriu a página. Recarregue para ver o valor atual.", ErrorKind.Conflict);

    public static DomainError BuyerInvalid { get; } = new("order.buyer.invalid", "Confira o CNPJ, o nome, o e-mail e o celular.");

    public static DomainError KeyTaken { get; } =
        new("order.key.taken", "Esse endereço já está em uso. Escolha outro; se a empresa já usa a SIPAT Online, fale com a gente no WhatsApp.", ErrorKind.Conflict);

    public static DomainError NotFound { get; } = new("order.not_found", "Este link de pedido não é válido.", ErrorKind.NotFound);

    public static DomainError NotPaid { get; } = new("order.not_paid", "O pagamento deste pedido ainda não foi confirmado.", ErrorKind.Conflict);

    /// <summary>The operation keeps the company of this order out.</summary>
    public static DomainError EntryBlocked { get; } =
        new("order.entry.blocked", "A entrada deste pedido não foi liberada. Fale com a gente no WhatsApp.", ErrorKind.Conflict);

    public static DomainError AlreadyUsed { get; } =
        new("order.already_used", "Este pedido não pode mais criar um portal. Se ele já foi criado, entre com o seu e-mail e a sua senha.", ErrorKind.Conflict);

    /// <summary>A payment notice without the secret agreed with the gateway: anyone could have sent it.</summary>
    public static DomainError NoticeForged { get; } = new("order.notice.forged", "Este aviso de pagamento não veio do Asaas.", ErrorKind.Unauthorized);

    public static DomainError ListForbidden { get; } =
        new("order.list.forbidden", "Somente a operação pode ver as vendas do site.", ErrorKind.Forbidden);

    /// <summary>The renewal ticket is not one, its time is over, or its company is not there.</summary>
    public static DomainError RenewalInvalid { get; } = new("order.renewal.invalid", "Este link de renovação venceu. Peça outro no painel da empresa.");

    /// <summary>The partner's purchase ticket is not one, its time is over, or its partner is not there or is turned off.</summary>
    public static DomainError PartnerInvalid { get; } = new("order.partner.invalid", "Este link de compra do parceiro venceu. Peça outro no painel do parceiro.");

    /// <summary>A renewal is asked for from inside a company, never from the operation's own address.</summary>
    public static DomainError RenewalNoCompany { get; } =
        new("order.renewal.no_company", "Peça outra SIPAT pelo painel da empresa.", ErrorKind.Forbidden);
}
