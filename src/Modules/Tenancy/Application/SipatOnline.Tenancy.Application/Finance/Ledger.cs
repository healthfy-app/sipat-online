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
            .Concat(orders.Where(order => IsPaid(order) || IsOwed(order)).Select(order => new LedgerEntry(
                order.Id, FinanceSaleOrigin.Site, order.CompanyId, order.Buyer.Company, DayOf(order),
                order.Value, order.People, IsPaid(order), null, order.Number, order.CreatedAt)))
            .OrderBy(entry => entry.Day)
            .ThenBy(entry => entry.At)
            .ThenBy(entry => entry.Id),
    ];

    private static bool IsPaid(SiteOrder order) => order.Payment == OrderPaymentStatus.Paid;

    private static bool IsOwed(SiteOrder order) => order is { Payment: OrderPaymentStatus.Pending, Entry: EntryStatus.Allowed, CompanyId: not null };

    private static DateOnly DayOf(SiteOrder order) =>
        IsOwed(order) && order.Charge?.Boleto is { } boleto ? boleto.DueOn : FinanceCalendar.Day(order.PaidAt ?? order.CreatedAt);
}
