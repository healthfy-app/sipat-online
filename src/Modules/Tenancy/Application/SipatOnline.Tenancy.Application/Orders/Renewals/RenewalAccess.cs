using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Domain.Orders;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Orders.Renewals;

/// <summary>
/// What a renewal does to its company, and how it is undone. Paid, or let in by the operation, it reopens the company: the
/// last open day goes to the later of today and the current one, plus 30, and the plan and the limit of people are the new
/// order's. Kept out or given back, the company goes back to what it had, kept in the order, while it still has what the
/// renewal gave; when something changed it since (another renewal, the operation by hand), only this renewal's days go. A
/// renewal whose money went back never reopens again. It never turns the company on or off, and it runs inside the
/// transaction of whoever calls, with the company held: what each renewal gives counts from what the one before it left.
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
        if (!await renewals.KeepPreviousAsync(order.Id, company.AccessUntil, company.Plan, company.MaxPeople, until, cancellationToken)) return;

        await dates.MoveAsync(company, company with { AccessUntil = until, Plan = order.Plan, MaxPeople = order.People },
            new AccessMove(actor, AccessOrigin.Renewal), cancellationToken);
    }

    public async Task RevertAsync(SiteOrder order, string actor, CancellationToken cancellationToken)
    {
        // what was kept is read again: the order in hand may be from before the renewal reopened the company
        if (order.RenewsCompanyId is not { } id || await orders.FindAsync(order.Id, cancellationToken) is not { PreviousPlan: { } plan } kept ||
            await companies.HoldAsync(id, cancellationToken) is not { } company ||
            !await renewals.ForgetPreviousAsync(order.Id, cancellationToken))
        {
            return;
        }

        var untouched = company.AccessUntil == kept.RenewedAccessUntil && company.Plan == kept.Plan && company.MaxPeople == kept.People;
        var previous = untouched
            ? company with { AccessUntil = kept.PreviousAccessUntil, Plan = plan, MaxPeople = kept.PreviousPeople }
            : company with { AccessUntil = DaysTakenBack(company.AccessUntil, kept.PreviousAccessUntil) };
        await dates.MoveAsync(company, previous, new AccessMove(actor, untouched ? AccessOrigin.RenewalUndone : AccessOrigin.RenewalDaysTaken), cancellationToken);
    }

    /// <summary>The date without this renewal's days, never before the one the company had when it came; with no date, none.</summary>
    private static DateOnly? DaysTakenBack(DateOnly? current, DateOnly? before)
    {
        if (current is not { } date) return null;
        var back = date.AddDays(-CompanyAccess.Days);
        return before is { } floor && floor > back ? floor : back;
    }
}
