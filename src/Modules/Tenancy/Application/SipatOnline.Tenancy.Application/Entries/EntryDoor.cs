using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders.Renewals;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>
/// Lets in, or keeps out, the company of an order that did not wait for the payment. The order says it and the company
/// follows: on, its address answers and the buyer gets the welcome; off, it keeps everything it has and answers nobody. The
/// order is moved first and read after, so that a company made at the same moment is seen. It runs inside the transaction of
/// whoever calls. The door of a renewal is another: it never turns its company on or off, and only moves what the renewal
/// gave it (<see cref="RenewalAccess"/>).
/// </summary>
public sealed class EntryDoor(ISiteEntryStore entries, CompanySwitch companies, ISiteMailOutbox mails, ISiteMailDesk desk, RenewalAccess renewals,
    TimeProvider clock)
{
    /// <summary>The order after its entry moved; null when the entry was not where it was said to be, and then nothing changed.</summary>
    public async Task<SiteOrder?> MoveAsync(Guid order, EntryStatus from, EntryStatus to, string actor, CancellationToken cancellationToken)
    {
        if (await entries.MoveAsync(order, from, to, clock.GetUtcNow(), cancellationToken) is not { } moved) return null;
        if (moved.IsRenewal)
        {
            await RenewAsync(moved, to, actor, cancellationToken);
            return moved;
        }

        // nobody created the password yet: the company is born as the entry says by then
        if (moved.CompanyId is not { } company)
        {
            // who paid at a closed door heard that it was closed: the link to create the password goes now
            if (to == EntryStatus.Allowed && moved.Status == SiteOrderStatus.Paid) await mails.AgainAsync(SiteMailKind.OrderPaid, order, TimeSpan.Zero, cancellationToken);
            return moved;
        }

        await companies.TurnAsync(company, to == EntryStatus.Allowed, actor, cancellationToken);
        await StartDaysAsync(moved, company, actor, cancellationToken);
        // each time the door opens the buyer is told, once the address has its certificate
        if (to == EntryStatus.Allowed) await mails.AgainAsync(SiteMailKind.PortalOpened, order, desk.WelcomeAfter, cancellationToken);
        return moved;
    }

    /// <summary>
    /// The company was turned on or off on its own screen: the entry of the order that opened it, when it has one, says the
    /// same. One let in there for the first time gets the welcome too; one that only comes back already knows its address.
    /// A renewal did not open the company, and its entry is not this switch's.
    /// </summary>
    public async Task FollowAsync(Guid companyId, bool isActive, string actor, CancellationToken cancellationToken)
    {
        var to = isActive ? EntryStatus.Allowed : EntryStatus.Blocked;
        if (await entries.OfCompanyAsync(companyId, cancellationToken) is not { IsRenewal: false } order || order.Entry == to ||
            await entries.MoveAsync(order.Id, order.Entry, to, clock.GetUtcNow(), cancellationToken) is not { } moved)
        {
            return;
        }

        await StartDaysAsync(moved, companyId, actor, cancellationToken);
        if (isActive) await mails.AddAsync(SiteMailKind.PortalOpened, order.Id, desk.WelcomeAfter, cancellationToken);
    }

    /// <summary>
    /// The first time a company comes in, from the door or from its own screen, the order keeps the moment and the company starts
    /// its thirty days. One let back in keeps the date it has, or goes on without one.
    /// </summary>
    private async Task StartDaysAsync(SiteOrder order, Guid company, string actor, CancellationToken cancellationToken)
    {
        if (!order.IsFirstLetIn) return;
        await entries.KeepLetInAsync(order.Id, clock.GetUtcNow(), cancellationToken);
        await companies.FirstDaysAsync(company, actor, cancellationToken);
    }

    /// <summary>
    /// Let in, a renewal reopens its company, and the buyer hears it: a paid one with the receipt, one that still owes its boleto
    /// with the news that the company is open again. Kept out or back to waiting, the company goes back to what it had.
    /// </summary>
    private async Task RenewAsync(SiteOrder order, EntryStatus to, string actor, CancellationToken cancellationToken)
    {
        if (to != EntryStatus.Allowed)
        {
            await renewals.RevertAsync(order, actor, cancellationToken);
            return;
        }

        // the money of it went back: letting it in opens nothing, and nobody is told that it did
        if (order.Payment == OrderPaymentStatus.Refunded) return;
        await renewals.ApplyAsync(order, actor, cancellationToken);
        var kind = order.Payment == OrderPaymentStatus.Paid ? SiteMailKind.OrderPaid : SiteMailKind.PortalOpened;
        await mails.AgainAsync(kind, order.Id, TimeSpan.Zero, cancellationToken);
    }
}
