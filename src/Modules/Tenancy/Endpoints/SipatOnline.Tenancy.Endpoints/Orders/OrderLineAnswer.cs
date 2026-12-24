using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Orders.Buyers;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Endpoints.Orders;

/// <summary>
/// An order of the site as the operation reads it, the same in its list of sales and in Pendentes: where its company is, where
/// its money is, and the customer whose CNPJ bought before it.
/// </summary>
internal sealed record OrderLineAnswer(
    Guid Id,
    string Number,
    DateTimeOffset CreatedAt,
    string Status,
    string Plan,
    int People,
    decimal Value,
    string Company,
    string Cnpj,
    string Key,
    string Name,
    string Email,
    string Phone,
    string Method,
    DateTimeOffset? PaidAt,
    // none while the buyer has not created the password: the company is only born then
    Guid? CompanyId,
    // another SIPAT of a company that exists: "Renovação · {empresa}", never a portal to open
    bool Renewal,
    // a company let in before its boleto was paid owes it, by DueOn
    bool LetIn,
    bool KeptOut,
    DateOnly? DueOn,
    // "CNPJ de cliente: {empresa}": the operation may join the order to it
    KnownCompany? KnownCompany,
    string Entry,
    DateTimeOffset? EntryAt,
    string Payment,
    bool PaidByHand,
    bool PaidAfterBlocked,
    OrderBoletoAnswer? Boleto,
    bool Overdue)
{
    public static OrderLineAnswer Of(EntryLine line)
    {
        var order = line.Order;
        return new OrderLineAnswer(
            order.Id,
            order.Number,
            order.CreatedAt,
            order.Status.ToString(),
            order.Plan.ToString(),
            order.People,
            order.Value,
            order.Buyer.Company,
            order.Buyer.Cnpj,
            order.Buyer.Key,
            order.Buyer.Name,
            order.Buyer.Email,
            order.Buyer.Phone,
            order.Method.ToString(),
            order.PaidAt,
            order.CompanyId,
            Renewal: order.IsRenewal,
            LetIn: order is { Entry: EntryStatus.Allowed, CompanyId: not null },
            KeptOut: !order.IsLetIn,
            order.Charge?.Boleto?.DueOn,
            line.Known,
            order.Entry.ToString(),
            order.EntryAt,
            order.Payment.ToString(),
            order.PaidByHand,
            PaidAfterBlocked: order.IsPaidAfterBlocked,
            OrderBoletoAnswer.Of(line),
            Overdue: line.IsOverdue);
    }
}
