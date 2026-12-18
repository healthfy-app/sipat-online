using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>To SIPAT Online, once an order is paid: there is a sale, with what the invoice needs. An answer goes to the buyer.</summary>
public sealed class OrderSoldLetter(ISiteOrderStore orders, ISiteMailDesk desk) : ISiteMailWriter
{
    public SiteMailKind Kind => SiteMailKind.OrderSold;

    public async Task<MailLetter?> WriteAsync(Guid reference, CancellationToken cancellationToken)
    {
        if (await orders.FindAsync(reference, cancellationToken) is not { } order || order.Status is SiteOrderStatus.Pending or SiteOrderStatus.Refunded)
            return null;

        var buyer = order.Buyer;
        var content = new MailContent(
            $"{buyer.Company} comprou o plano {OrderWords.Plan(order)}.",
            "Venda no site",
            $"{buyer.Company} comprou:",
            OrderWords.Money(order.Value),
            [$"{Paid(order)} {Next(order)}"])
        {
            FactsTitle = "Dados da venda",
            Facts =
            [
                new("Empresa", buyer.Company),
                new("CNPJ", buyer.Cnpj),
                new("Quem comprou", buyer.Name),
                new("E-mail", buyer.Email),
                new("Celular", buyer.Phone),
                new("Plano", OrderWords.Plan(order)),
                new("Valor", OrderWords.Money(order.Value)),
                new("Pedido", order.Number),
            ],
            Closing = ["Para falar com o comprador, é só responder a este e-mail."],
        };
        return new MailLetter(desk.Operation, buyer.Email, buyer.Name,
            $"Venda no site: {buyer.Company} - {order.Plan}, {OrderWords.Money(order.Value)}", content);
    }

    private static string Paid(SiteOrder order) => order switch
    {
        { PaidByHand: true } => $"O pedido {order.Number} foi marcado como pago pela operação.",
        { Method: PaymentMethod.Boleto } => $"O boleto do pedido {order.Number} foi pago.",
        _ => $"O pedido {order.Number} foi pago no site.",
    };

    private static string Next(SiteOrder order) => order switch
    {
        { IsLetIn: false } => "Falta emitir a nota fiscal. A entrada desta empresa está fechada: abra em Pendentes, se for o caso.",
        { IsRenewal: true } => "Falta emitir a nota fiscal. É uma renovação: a empresa já tem o portal, e a data, o plano e o limite dela já mudaram.",
        { CompanyId: not null, Entry: not EntryStatus.None } => "Falta emitir a nota fiscal. A empresa já tem o portal.",
        _ => "Falta emitir a nota fiscal; o comprador recebe à parte o link para criar o acesso.",
    };
}
