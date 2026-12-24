using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Orders.Renewals;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>
/// What joining an order to the company of a customer does, inside the transaction of whoever calls. The order becomes a
/// renewal of that company, and from then on every move of it acts there: one already paid, or let in, renews it now, and one
/// that waits renews it when paid or let in, as any renewal. A company the order had opened is turned off, never deleted
/// (<see cref="MadeCompanyOff"/>); nothing of it is copied.
/// </summary>
public sealed class CompanyJoin(ISiteRenewalStore renewals, ISiteOrderStore orders, RenewalAccess access, MadeCompanyOff off)
{
    /// <summary>The order as it is after it was joined; null when it changed since it was read, and then nothing changed.</summary>
    public async Task<SiteOrder?> JoinAsync(SiteOrder order, CompanySettings company, string actor, CancellationToken cancellationToken)
    {
        if (!await renewals.JoinAsync(order.Id, order.CompanyId, company.Id, company.Key, cancellationToken) ||
            await orders.FindAsync(order.Id, cancellationToken) is not { } joined)
        {
            return null;
        }

        // the order no longer points to it, so turning it off moves no entry of the order
        if (order.CompanyId is { } made) await off.TurnOffAsync(made, order.Buyer.Key, company, joined, actor, cancellationToken);
        if (joined.IsLetIn && (joined.Payment == OrderPaymentStatus.Paid || joined.Entry == EntryStatus.Allowed))
            await access.ApplyAsync(joined, actor, cancellationToken);
        return await orders.FindAsync(order.Id, cancellationToken) ?? joined;
    }
}
