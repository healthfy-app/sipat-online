using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>What the finance screen reads besides the sales written by hand: the companies and the site's orders that are sales.</summary>
public interface IFinanceQueries
{
    /// <summary>Every company, the ones turned off too.</summary>
    Task<IReadOnlyList<FinanceCompany>> CompaniesAsync(CancellationToken cancellationToken);

    Task<FinanceCompany?> CompanyAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// The orders of the site whose money came in and stayed, and the ones of a company the operation let in before the
    /// payment, which owes it. Never the refunded ones, nor a purchase nobody paid and nobody uses.
    /// </summary>
    Task<IReadOnlyList<SiteOrder>> SiteSalesAsync(CancellationToken cancellationToken);
}
