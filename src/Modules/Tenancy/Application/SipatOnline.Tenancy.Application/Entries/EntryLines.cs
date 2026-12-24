using SipatOnline.Tenancy.Application.Orders.Buyers;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>
/// The lines of the operation's screen, each with the company of the customer whose CNPJ bought before it, asked once for the
/// whole list. A renewal is of its company already, and an order is never marked with the company it opened itself; of two
/// companies of the same CNPJ, the newest is named.
/// </summary>
public sealed class EntryLines(IKnownCompanies known, TimeProvider clock)
{
    public async Task<IReadOnlyList<EntryLine>> OfAsync(IReadOnlyList<SiteOrder> orders, CancellationToken cancellationToken)
    {
        var asked = orders.Where(order => !order.IsRenewal).Select(order => order.Buyer.Cnpj).Distinct().ToList();
        var customers = (asked.Count == 0 ? [] : await known.OfAsync(asked, cancellationToken)).ToLookup(row => row.Cnpj);
        return [.. orders.Select(order => EntryLine.Of(order, clock, order.IsRenewal ? null : KnownOf(order, customers[order.Buyer.Cnpj])))];
    }

    public async Task<EntryLine> OfAsync(SiteOrder order, CancellationToken cancellationToken) => (await OfAsync([order], cancellationToken))[0];

    /// <summary>The company of the newest order of the same CNPJ made before this one.</summary>
    private static KnownCompany? KnownOf(SiteOrder order, IEnumerable<KnownOrder> previous) =>
        previous.Where(row => IsAnother(row, order)).MaxBy(row => row.CreatedAt)?.Company;

    /// <summary>Made before the order, and of a company the order did not open itself.</summary>
    private static bool IsAnother(KnownOrder row, SiteOrder order) =>
        row.OrderId != order.Id && row.CreatedAt < order.CreatedAt && row.Company.Id != order.CompanyId;
}
