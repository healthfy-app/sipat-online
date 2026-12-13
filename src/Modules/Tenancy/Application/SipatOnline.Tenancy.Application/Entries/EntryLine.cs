using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>One line of the operation's screen: the order, and whether its boleto passed the due day without being paid.</summary>
public sealed record EntryLine(SiteOrder Order, bool IsOverdue)
{
    public static EntryLine Of(SiteOrder order, TimeProvider clock) => new(order, order.IsOverdueAt(clock.GetUtcNow()));
}
