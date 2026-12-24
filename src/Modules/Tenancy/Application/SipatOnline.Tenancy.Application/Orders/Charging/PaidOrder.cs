using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders.Renewals;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Orders.Charging;

/// <summary>
/// What follows from an order that was paid, by the gateway's word or by the operation's, inside the transaction that marked
/// it: a company still waiting at the door comes in, and the buyer and the operation are told. One the operation keeps out
/// stays out until the operation says otherwise. A renewal paid without ever waiting at the door, by Pix or card, reopens its
/// company here; one let in before already did, and it is not done twice. Given back, a renewal is undone.
/// </summary>
public sealed class PaidOrder(EntryDoor door, ISiteOrderStore orders, RenewalAccess renewals, ISiteMailOutbox mails)
{
    public async Task FollowAsync(Guid order, string actor, CancellationToken cancellationToken)
    {
        if (await door.MoveAsync(order, EntryStatus.Waiting, EntryStatus.Allowed, actor, cancellationToken) is null &&
            await orders.FindAsync(order, cancellationToken) is { IsRenewal: true, IsLetIn: true } renewal)
        {
            await renewals.ApplyAsync(renewal, actor, cancellationToken);
        }

        await mails.AddAsync(SiteMailKind.OrderPaid, order, TimeSpan.Zero, cancellationToken);
        await mails.AddAsync(SiteMailKind.OrderSold, order, TimeSpan.Zero, cancellationToken);
    }

    /// <summary>
    /// The money of the order went back, by the gateway's word or by the operation's, inside the transaction that marked it: a
    /// renewal takes its company back to the date, plan and limit it had. A company that was opened stays as it is: that is
    /// another decision.
    /// </summary>
    public async Task GivenBackAsync(SiteOrder order, string actor, CancellationToken cancellationToken)
    {
        if (order.IsRenewal) await renewals.RevertAsync(order, actor, cancellationToken);
    }
}
