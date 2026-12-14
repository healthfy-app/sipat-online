using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>
/// One line of the operation's screen: the order, whether the day its money was expected has passed, and whether its boleto
/// can no longer be paid, because its last day passed or the banks did not take it.
/// </summary>
public sealed record EntryLine(SiteOrder Order, bool IsOverdue, bool IsOver)
{
    public static EntryLine Of(SiteOrder order, TimeProvider clock)
    {
        var now = clock.GetUtcNow();
        return new EntryLine(order, order.IsOverdueAt(now), order.Charge is { Boleto: not null } charge && charge.IsOverAt(now));
    }
}
