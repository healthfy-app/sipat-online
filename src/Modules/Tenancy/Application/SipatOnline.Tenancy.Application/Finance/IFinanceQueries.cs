using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>What the finance screen reads besides the sales written by hand: the companies and the site's paid orders.</summary>
public interface IFinanceQueries
{
    /// <summary>Every company, the ones turned off too.</summary>
    Task<IReadOnlyList<FinanceCompany>> CompaniesAsync(CancellationToken cancellationToken);

    Task<FinanceCompany?> CompanyAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The orders of the site whose money came in and stayed: paid or already with a portal, never the refunded ones.</summary>
    Task<IReadOnlyList<SiteOrder>> PaidSiteOrdersAsync(CancellationToken cancellationToken);
}
