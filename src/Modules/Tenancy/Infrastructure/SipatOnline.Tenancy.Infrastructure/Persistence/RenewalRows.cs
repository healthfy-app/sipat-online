using SipatOnline.Infrastructure.Persistence.Tenancy;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>What counts as a renewal of a company, for whoever lists them, counts them or undoes one.</summary>
internal static class RenewalRows
{
    /// <summary>The orders that reopened a company and were not undone: only those keep what it had before, its plan with it.</summary>
    public static IQueryable<SiteOrderEntity> Renewing(this IQueryable<SiteOrderEntity> orders) =>
        orders.Where(order => order.RenewsCompanyId != null && order.PreviousPlan != null);

    /// <summary>The changes of the last open day with which the operation opened a closed company.</summary>
    public static IQueryable<CompanyAccessChangeEntity> Reopening(this IQueryable<CompanyAccessChangeEntity> changes) =>
        changes.Where(change => change.IsReopening);
}
