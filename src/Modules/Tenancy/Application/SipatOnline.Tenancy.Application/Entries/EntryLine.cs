using SipatOnline.Tenancy.Application.Orders.Buyers;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>
/// One line of the operation's screen: the order, whether the day its money was expected has passed, whether its boleto
/// can no longer be paid, because its last day passed or the banks did not take it, and the company of the customer whose
/// CNPJ bought before (<see cref="Known"/>), which the operation may join it to.
/// </summary>
public sealed record EntryLine(SiteOrder Order, bool IsOverdue, bool IsOver, KnownCompany? Known = null)
{
    public static EntryLine Of(SiteOrder order, TimeProvider clock, KnownCompany? known = null)
    {
        var now = clock.GetUtcNow();
        return new EntryLine(order, order.IsOverdueAt(now), order.Charge is { Boleto: not null } charge && charge.IsOverAt(now), known);
    }
}
