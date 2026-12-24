using SipatOnline.Tenancy.Domain.Finance;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>What the finance screen reads: the companies and their sales, the ones written by hand and the site's orders that are sales.</summary>
public interface IFinanceQueries
{
    /// <summary>Every company, the ones turned off too.</summary>
    Task<IReadOnlyList<FinanceCompany>> CompaniesAsync(CancellationToken cancellationToken);

    Task<FinanceCompany?> CompanyAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The sales written by hand that the span asks for.</summary>
    Task<IReadOnlyList<DirectSale>> DirectSalesAsync(SalesSpan span, CancellationToken cancellationToken);

    /// <summary>
    /// The orders of the site that the span asks for, of those whose money came in and stayed, and of a company the operation
    /// let in before the payment, which owes it. Never the refunded ones, nor a purchase nobody paid and nobody uses.
    /// </summary>
    Task<IReadOnlyList<SiteOrder>> SiteSalesAsync(SalesSpan span, CancellationToken cancellationToken);

    /// <summary>Every year that has a sale of a company that is no demonstration, whatever year is on the screen.</summary>
    Task<IReadOnlyList<int>> YearsAsync(CancellationToken cancellationToken);
}
