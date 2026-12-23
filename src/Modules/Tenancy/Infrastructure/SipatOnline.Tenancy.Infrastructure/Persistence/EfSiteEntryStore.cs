using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>
/// The entries are columns of the orders themselves. Each change is one update that the database decides: of two operators at
/// the same order, only one finds it as it was read.
/// </summary>
public sealed class EfSiteEntryStore(PlatformDbContext db) : ISiteEntryStore
{
    /// <summary>The orders with an entry, but for those whose company is a demonstration or no longer exists: there is nobody to let in.</summary>
    private IQueryable<SiteOrderEntity> Entries => db.SiteOrders.AsNoTracking().Where(item => item.Entry != (int)EntryStatus.None &&
        (item.OpenedCompanyId == null || db.Tenants.Any(company => company.Id == item.OpenedCompanyId && !company.IsDemo)));

    public async Task<IReadOnlyList<SiteOrder>> LatestAsync(int take, CancellationToken cancellationToken) =>
        await Entries.OrderByDescending(item => item.CreatedAt).Take(take).Select(EfSiteOrderStore.ToOrder).ToListAsync(cancellationToken);

    public Task<int> CountWaitingAsync(CancellationToken cancellationToken) =>
        Entries.CountAsync(item => item.Status != (int)SiteOrderStatus.Refunded &&
            ((item.Entry == (int)EntryStatus.Waiting && item.OpenedCompanyId != null) ||
                (item.Entry == (int)EntryStatus.Blocked && item.PaidAt > item.EntryAt)), cancellationToken);

    public Task<SiteOrder?> OfCompanyAsync(Guid companyId, CancellationToken cancellationToken) =>
        db.SiteOrders.AsNoTracking().Where(item => item.OpenedCompanyId == companyId && item.RenewsCompanyId == null && item.Entry != (int)EntryStatus.None)
            .OrderBy(item => item.CreatedAt).Select(EfSiteOrderStore.ToOrder).FirstOrDefaultAsync(cancellationToken);

    public async Task<SiteOrder?> MoveAsync(Guid id, EntryStatus from, EntryStatus to, DateTimeOffset at, CancellationToken cancellationToken)
    {
        var isMoved = await One(id).Where(item => item.Entry == (int)from).ExecuteUpdateAsync(set => set
            .SetProperty(item => item.Entry, (int)to)
            .SetProperty(item => item.EntryAt, at), cancellationToken) == 1;
        return isMoved ? await One(id).AsNoTracking().Select(EfSiteOrderStore.ToOrder).SingleAsync(cancellationToken) : null;
    }

    public async Task<bool> SayPaymentAsync(Guid id, SiteOrderStatus seen, OrderPaymentStatus payment, DateTimeOffset at, CancellationToken cancellationToken)
    {
        var order = One(id).Where(item => item.Status == (int)seen);
        return await (payment switch
        {
            OrderPaymentStatus.Paid => order.ExecuteUpdateAsync(set => set
                .SetProperty(item => item.Status, item => item.OpenedCompanyId == null ? (int)SiteOrderStatus.Paid : (int)SiteOrderStatus.Active)
                // one that had been paid and was given back by mistake goes back to what it was
                .SetProperty(item => item.PaidByHand, item => item.PaidByHand || item.PaidAt == null)
                .SetProperty(item => item.PaidAt, item => item.PaidAt ?? at), cancellationToken),
            OrderPaymentStatus.Refunded => order.ExecuteUpdateAsync(set => set
                .SetProperty(item => item.Status, (int)SiteOrderStatus.Refunded), cancellationToken),
            // only what the operation said is unsaid: the bank may have confirmed it since it was read
            _ => order.Where(item => item.PaidByHand).ExecuteUpdateAsync(set => set
                .SetProperty(item => item.Status, (int)SiteOrderStatus.Pending)
                .SetProperty(item => item.PaidByHand, false)
                .SetProperty(item => item.PaidAt, (DateTimeOffset?)null), cancellationToken),
        }) == 1;
    }

    private IQueryable<SiteOrderEntity> One(Guid id) => db.SiteOrders.Where(item => item.Id == id);
}
