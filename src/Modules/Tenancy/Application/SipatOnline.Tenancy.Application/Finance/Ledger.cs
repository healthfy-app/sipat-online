using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>
/// Every sale in one list, the oldest first: the ones written by hand and the site's orders. An order counts on the day its
/// payment was confirmed. One still waiting for the payment is no sale yet, unless the operation let the company in before
/// it: then it is owed, by the day its boleto falls due.
/// </summary>
internal static class Ledger
{
    public static IReadOnlyList<LedgerEntry> Of(IReadOnlyList<DirectSale> direct, IReadOnlyList<SiteOrder> orders) =>
    [
        .. direct.Select(sale => new LedgerEntry(sale.Id, FinanceSaleOrigin.Direct, sale.CompanyId, sale.Company, sale.Day, sale.Value,
                sale.People, sale.Received, sale.Note, null, sale.CreatedAt))
            .Concat(orders.Where(order => IsPaid(order) || order.IsOwed).Select(order => new LedgerEntry(
                order.Id, FinanceSaleOrigin.Site, order.CompanyId, order.Buyer.Company, order.DueOn ?? Brasilia.DateOf(order.PaidAt ?? order.CreatedAt),
                order.Value, order.People, IsPaid(order), null, order.Number, order.CreatedAt)))
            .OrderBy(entry => entry.Day)
            .ThenBy(entry => entry.At)
            .ThenBy(entry => entry.Id),
    ];

    private static bool IsPaid(SiteOrder order) => order.Payment == OrderPaymentStatus.Paid;
}
