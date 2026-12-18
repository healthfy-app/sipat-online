using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>
/// Lets in, or keeps out, the company of an order that did not wait for the payment. The order says it and the company
/// follows: on, its address answers and the buyer gets the welcome; off, it keeps everything it has and answers nobody. The
/// order is moved first and read after, so that a company made at the same moment is seen. It runs inside the transaction of
/// whoever calls.
/// </summary>
public sealed class EntryDoor(ISiteEntryStore entries, ICompanySettingsStore companies, IAuditTrail audit, ISiteMailOutbox mails, ISiteMailDesk desk,
    TimeProvider clock)
{
    /// <summary>The order after its entry moved; null when the entry was not where it was said to be, and then nothing changed.</summary>
    public async Task<SiteOrder?> MoveAsync(Guid order, EntryStatus from, EntryStatus to, string actor, CancellationToken cancellationToken)
    {
        if (await entries.MoveAsync(order, from, to, clock.GetUtcNow(), cancellationToken) is not { } moved) return null;
        // nobody created the password yet: the company is born as the entry says by then
        if (moved.CompanyId is not { } company)
        {
            // who paid at a closed door heard that it was closed: the link to create the password goes now
            if (to == EntryStatus.Allowed && moved.Status == SiteOrderStatus.Paid) await mails.AgainAsync(SiteMailKind.OrderPaid, order, TimeSpan.Zero, cancellationToken);
            return moved;
        }

        await TurnAsync(company, to == EntryStatus.Allowed, from == EntryStatus.Waiting, actor, cancellationToken);
        // each time the door opens the buyer is told, once the address has its certificate
        if (to == EntryStatus.Allowed) await mails.AgainAsync(SiteMailKind.PortalOpened, order, desk.WelcomeAfter, cancellationToken);
        return moved;
    }

    /// <summary>
    /// The company was turned on or off on its own screen: the entry of the order that opened it, when it has one, says the
    /// same. One let in there for the first time gets the welcome too; one that only comes back already knows its address.
    /// </summary>
    public async Task FollowAsync(Guid companyId, bool isActive, string actor, CancellationToken cancellationToken)
    {
        var to = isActive ? EntryStatus.Allowed : EntryStatus.Blocked;
        if (await entries.OfCompanyAsync(companyId, cancellationToken) is not { } order || order.Entry == to ||
            await entries.MoveAsync(order.Id, order.Entry, to, clock.GetUtcNow(), cancellationToken) is null)
        {
            return;
        }

        // only a company let in for the first time, from the door, starts its thirty days; one let back in keeps what it has
        if (isActive && order.Entry == EntryStatus.Waiting && await companies.FindAsync(companyId, cancellationToken) is { AccessUntil: null } company)
            await GiveFirstDaysAsync(company, actor, cancellationToken);
        if (isActive) await mails.AddAsync(SiteMailKind.PortalOpened, order.Id, desk.WelcomeAfter, cancellationToken);
    }

    private async Task TurnAsync(Guid companyId, bool isOn, bool firstTime, string actor, CancellationToken cancellationToken)
    {
        if (await companies.FindAsync(companyId, cancellationToken) is not { } company || company.IsActive == isOn) return;
        await audit.WriteAsync(new AuditRecord(actor, new TenantId(companyId), isOn ? "tenant.reactivated" : "tenant.deactivated", "tenant",
            companyId.ToString("D"), clock.GetUtcNow()), cancellationToken);
        // turned off, the date stays as it is; let in from waiting with none, this is the day the company opens
        if (isOn && firstTime && company.AccessUntil is null)
        {
            await GiveFirstDaysAsync(company with { IsActive = true }, actor, cancellationToken);
            return;
        }

        await companies.SaveAsync(company with { IsActive = isOn }, cancellationToken);
    }

    /// <summary>The thirty days of a company of the site, from today, saved with the record of who gave them.</summary>
    private async Task GiveFirstDaysAsync(CompanySettings company, string actor, CancellationToken cancellationToken)
    {
        var until = CompanyAccess.FirstUntil(Brasilia.Today(clock));
        await audit.WriteAsync(new AuditRecord(actor, new TenantId(company.Id), "tenant.access_until", "tenant", company.Id.ToString("D"), clock.GetUtcNow(),
            AccessDetail.Of(company.AccessUntil, until) + " · compra"), cancellationToken);
        await companies.SaveAsync(company with { AccessUntil = until }, cancellationToken);
    }
}
