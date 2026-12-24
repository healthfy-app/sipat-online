using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Tenancy.Application.Orders.Renewals;
using SipatOnline.Tenancy.Domain.Orders;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>The renewals are columns of the orders themselves; what a renewal keeps is changed by one update that the database decides.</summary>
public sealed class EfSiteRenewalStore(PlatformDbContext db) : ISiteRenewalStore
{
    public Task<SiteOrder?> LastOfCompanyAsync(Guid companyId, CancellationToken cancellationToken) =>
        db.SiteOrders.AsNoTracking().Where(item => item.OpenedCompanyId == companyId)
            .OrderByDescending(item => item.CreatedAt).Select(EfSiteOrderStore.ToOrder).FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<SiteOrder>> CountedOfCompanyAsync(Guid companyId, CancellationToken cancellationToken) =>
        await db.SiteOrders.AsNoTracking().Where(item => item.RenewsCompanyId == companyId && item.PreviousPlan != null)
            .Select(EfSiteOrderStore.ToOrder).ToListAsync(cancellationToken);

    public async Task<bool> KeepPreviousAsync(Guid id, CompanyTerm previous, DateOnly renewedUntil, CancellationToken cancellationToken) =>
        await KeepAsync(One(id).Where(item => item.RenewsCompanyId != null && item.PreviousPlan == null), previous, renewedUntil, cancellationToken) == 1;

    public Task MovePreviousAsync(SiteOrder renewal, CancellationToken cancellationToken) =>
        renewal.Previous is { } previous
            ? KeepAsync(One(renewal.Id).Where(item => item.PreviousPlan != null), previous, renewal.RenewedAccessUntil, cancellationToken)
            : Task.CompletedTask;

    public async Task<bool> ForgetPreviousAsync(Guid id, CancellationToken cancellationToken) =>
        await One(id).Where(item => item.PreviousPlan != null).ExecuteUpdateAsync(set => set
            .SetProperty(item => item.PreviousAccessUntil, (DateOnly?)null)
            .SetProperty(item => item.PreviousPlan, (int?)null)
            .SetProperty(item => item.PreviousPeople, (int?)null)
            .SetProperty(item => item.RenewedAccessUntil, (DateOnly?)null), cancellationToken) == 1;

    public async Task<bool> JoinAsync(Guid id, Guid? seenCompanyId, Guid companyId, string key, CancellationToken cancellationToken) =>
        await One(id).Where(item => item.RenewsCompanyId == null && item.Status != (int)SiteOrderStatus.Refunded && item.OpenedCompanyId == seenCompanyId)
            .ExecuteUpdateAsync(set => set
                .SetProperty(item => item.RenewsCompanyId, companyId)
                .SetProperty(item => item.OpenedCompanyId, companyId)
                .SetProperty(item => item.Key, key)
                // a paid one that had no company yet has one now: there is no password to create
                .SetProperty(item => item.Status, item => item.Status == (int)SiteOrderStatus.Paid ? (int)SiteOrderStatus.Active : item.Status), cancellationToken) == 1;

    private static Task<int> KeepAsync(IQueryable<SiteOrderEntity> renewal, CompanyTerm previous, DateOnly? renewedUntil, CancellationToken cancellationToken)
    {
        var plan = (int)previous.Plan;
        return renewal.ExecuteUpdateAsync(set => set
            .SetProperty(item => item.PreviousAccessUntil, previous.Until)
            .SetProperty(item => item.PreviousPlan, plan)
            .SetProperty(item => item.PreviousPeople, previous.People)
            .SetProperty(item => item.RenewedAccessUntil, renewedUntil), cancellationToken);
    }

    private IQueryable<SiteOrderEntity> One(Guid id) => db.SiteOrders.Where(item => item.Id == id);
}
