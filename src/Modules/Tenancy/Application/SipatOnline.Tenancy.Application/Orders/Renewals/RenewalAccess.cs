using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Domain.Orders;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Orders.Renewals;

/// <summary>
/// What a renewal does to its company, and how it is undone. Paid, or let in by the operation, it reopens the company: the
/// last open day goes to the later of today and the current one, plus 30, and the plan and the limit of people are the new
/// order's. Kept out or given back, the company goes back to what it had, kept in the order, while it still has what the
/// renewal gave; when something changed it since (another renewal, the operation by hand), only this renewal's days go, from
/// the company and from the renewals that came after it. A renewal whose money went back never reopens again. It never turns
/// the company on or off, and it runs inside the transaction of whoever calls, with the company held: what each renewal gives
/// counts from what the one before it left.
/// </summary>
public sealed class RenewalAccess(ISiteOrderStore orders, ISiteRenewalStore renewals, ICompanySettingsStore companies, AccessDates dates, TimeProvider clock)
{
    public async Task ApplyAsync(SiteOrder order, string actor, CancellationToken cancellationToken)
    {
        if (order.RenewsCompanyId is not { } id || await orders.FindAsync(order.Id, cancellationToken) is not { } now ||
            now.Payment == OrderPaymentStatus.Refunded || await companies.HoldAsync(id, cancellationToken) is not { } company)
        {
            return;
        }

        var until = CompanyAccess.RenewedUntil(company.AccessUntil, Brasilia.Today(clock));
        // the first to keep what the company had is the one that reopens it: a second call, or a second notice, finds it kept
        if (!await renewals.KeepPreviousAsync(order.Id, company.Term, until, cancellationToken)) return;

        await dates.MoveAsync(company, company.With(new CompanyTerm(until, order.Plan, order.People)), new AccessMove(actor, AccessOrigin.Renewal), cancellationToken);
    }

    public async Task RevertAsync(SiteOrder order, string actor, CancellationToken cancellationToken)
    {
        // what was kept is read with the company held: the order in hand may be from before the renewal reopened the company, and
        // another renewal undone at this moment changes what this one keeps
        if (order.RenewsCompanyId is not { } id || await companies.HoldAsync(id, cancellationToken) is not { } company ||
            await orders.FindAsync(order.Id, cancellationToken) is not { Previous: { } before } undone ||
            !await renewals.ForgetPreviousAsync(order.Id, cancellationToken))
        {
            return;
        }

        foreach (var renewal in await renewals.CountedOfCompanyAsync(id, cancellationToken))
        {
            var moved = renewal.Without(undone);
            if (moved != renewal) await renewals.MovePreviousAsync(moved, cancellationToken);
        }

        var origin = company.Term == undone.Given ? AccessOrigin.RenewalUndone : AccessOrigin.RenewalDaysTaken;
        await dates.MoveAsync(company, company.With(company.Term.Without(undone.Given, before)), new AccessMove(actor, origin), cancellationToken);
    }
}
