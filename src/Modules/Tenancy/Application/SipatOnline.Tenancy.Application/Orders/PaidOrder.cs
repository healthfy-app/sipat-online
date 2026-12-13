using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// What follows from an order that was paid, by the gateway's word or by the operation's, inside the transaction that marked
/// it: a company still waiting at the door comes in, and the buyer and the operation are told. One the operation keeps out
/// stays out until the operation says otherwise.
/// </summary>
public sealed class PaidOrder(EntryDoor door, ISiteMailOutbox mails)
{
    public async Task FollowAsync(Guid order, string actor, CancellationToken cancellationToken)
    {
        await door.MoveAsync(order, EntryStatus.Waiting, EntryStatus.Allowed, actor, cancellationToken);
        await mails.AddAsync(SiteMailKind.OrderPaid, order, TimeSpan.Zero, cancellationToken);
        await mails.AddAsync(SiteMailKind.OrderSold, order, TimeSpan.Zero, cancellationToken);
    }
}
