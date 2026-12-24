using SipatOnline.Tenancy.Domain.Orders;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Orders.Renewals;

/// <summary>
/// The renewals among the orders: what a company bought last, and what a renewal keeps of its company to give back. Each
/// change is one conditional update that says whether it was this call that made it.
/// </summary>
public interface ISiteRenewalStore
{
    /// <summary>The newest order of a company, the one that opened it or a renewal; null when it never bought on the site.</summary>
    Task<SiteOrder?> LastOfCompanyAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>The renewals of a company that still count: each reopened it, and keeps what the company had before.</summary>
    Task<IReadOnlyList<SiteOrder>> CountedOfCompanyAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>
    /// Keeps in a renewal what its company had before it, and the date it gives. False when it keeps them already, because the
    /// renewal reopened the company before: then nothing changes.
    /// </summary>
    Task<bool> KeepPreviousAsync(Guid id, CompanyTerm previous, DateOnly renewedUntil, CancellationToken cancellationToken);

    /// <summary>Changes what a renewal that counts keeps and the date it gave, once one that came before it was undone.</summary>
    Task MovePreviousAsync(SiteOrder renewal, CancellationToken cancellationToken);

    /// <summary>Forgets what a renewal kept, once it was given back to the company. False when it kept nothing.</summary>
    Task<bool> ForgetPreviousAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Makes an order of the common checkout a renewal of a company that exists: it renews it, belongs to it and has its
    /// address, and a paid one has its company now. False when the order is a renewal already, its money went back, or its
    /// company is not <paramref name="seenCompanyId"/> any more, because the buyer created the password meanwhile.
    /// </summary>
    Task<bool> JoinAsync(Guid id, Guid? seenCompanyId, Guid companyId, string key, CancellationToken cancellationToken);
}
