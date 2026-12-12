using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>
/// Every sale in one list, the oldest first: the ones written by hand and the site's paid orders. An order counts on the
/// day its payment was confirmed and is always received; one still waiting for the payment is no sale yet.
/// </summary>
internal static class Ledger
{
    public static IReadOnlyList<LedgerEntry> Of(IReadOnlyList<DirectSale> direct, IReadOnlyList<SiteOrder> orders) =>
    [
        .. direct.Select(sale => new LedgerEntry(sale.Id, FinanceSaleOrigin.Direct, sale.CompanyId, sale.Company, sale.Day, sale.Value,
                sale.People, sale.Received, sale.Note, null, sale.CreatedAt))
            .Concat(orders.Where(order => order.Status is SiteOrderStatus.Paid or SiteOrderStatus.Active).Select(order => new LedgerEntry(
                order.Id, FinanceSaleOrigin.Site, order.CompanyId, order.Buyer.Company, FinanceCalendar.Day(order.PaidAt ?? order.CreatedAt),
                order.Value, order.People, true, null, order.Number, order.CreatedAt)))
            .OrderBy(entry => entry.Day)
            .ThenBy(entry => entry.At)
            .ThenBy(entry => entry.Id),
    ];
}
