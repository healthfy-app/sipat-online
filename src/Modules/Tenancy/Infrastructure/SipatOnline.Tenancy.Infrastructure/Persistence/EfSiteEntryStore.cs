using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Domain.Entries;
using SipatOnline.Tenancy.Domain.Orders;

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

    public async Task<Page<SiteOrder>> PageAsync(EntryFilter filter, PageRequest page, DateOnly today, CancellationToken cancellationToken)
    {
        var found = Of(Of(Entries.Matching(filter.Search), filter.Group), filter.Figure, today);
        if (filter.CompanyId is { } company) found = found.Where(item => item.OpenedCompanyId == company);
        var total = await found.CountAsync(cancellationToken);
        var orders = await Sorted(found, filter.Group, today).Skip(page.Offset).Take(page.Limit).Select(EfSiteOrderStore.ToOrder).ToListAsync(cancellationToken);
        return page.Of(orders, total);
    }

    public async Task<IReadOnlyList<EntryTally>> TallyAsync(string? search, DateOnly today, CancellationToken cancellationToken)
    {
        var start = Brasilia.StartOf(today);
        return await Entries.Matching(search)
            .GroupBy(item => new
            {
                item.Entry,
                item.Status,
                HasCompany = item.OpenedCompanyId != null,
                IsPaidAfterBlocked = item.Entry == (int)EntryStatus.Blocked && item.PaidAt > item.EntryAt &&
                    (item.Status == (int)SiteOrderStatus.Paid || item.Status == (int)SiteOrderStatus.Active),
                // by the day of its boleto or, of a company that came in and left the boleto, by the day it bought
                IsOverdue = item.Status == (int)SiteOrderStatus.Pending && (item.BoletoDueOn != null
                    ? item.BoletoDueOn < today
                    : item.Entry == (int)EntryStatus.Allowed && item.OpenedCompanyId != null && item.CreatedAt < start)
            })
            .Select(same => new EntryTally((EntryStatus)same.Key.Entry, (SiteOrderStatus)same.Key.Status, same.Key.HasCompany, same.Key.IsPaidAfterBlocked,
                same.Key.IsOverdue, same.Count(), same.Sum(item => item.Value)))
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountWaitingAsync(CancellationToken cancellationToken) =>
        Ready(Entries).CountAsync(cancellationToken);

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

    public Task KeepLetInAsync(Guid id, DateTimeOffset at, CancellationToken cancellationToken) =>
        One(id).Where(item => item.LetInAt == null).ExecuteUpdateAsync(set => set.SetProperty(item => item.LetInAt, at), cancellationToken);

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

    /// <summary>The orders of each list of the screen: what <see cref="EntryTally.Place"/> says, in the words of the database.</summary>
    private static IQueryable<SiteOrderEntity> Of(IQueryable<SiteOrderEntity> entries, EntryGroup? group) => group switch
    {
        EntryGroup.Pending => entries.Where(item =>
            (item.Entry == (int)EntryStatus.Waiting && item.Status != (int)SiteOrderStatus.Refunded) ||
            (item.Entry == (int)EntryStatus.Allowed && item.Status == (int)SiteOrderStatus.Pending) ||
            (item.Entry == (int)EntryStatus.Blocked && item.PaidAt > item.EntryAt &&
                (item.Status == (int)SiteOrderStatus.Paid || item.Status == (int)SiteOrderStatus.Active))),
        EntryGroup.Settled => entries.Where(item => item.Entry == (int)EntryStatus.Allowed &&
            (item.Status == (int)SiteOrderStatus.Paid || item.Status == (int)SiteOrderStatus.Active)),
        EntryGroup.Closed => entries.Where(item => item.Status == (int)SiteOrderStatus.Refunded || (item.Entry == (int)EntryStatus.Blocked &&
            (item.Status == (int)SiteOrderStatus.Pending || item.PaidAt == null || item.EntryAt == null || item.PaidAt <= item.EntryAt))),
        _ => entries,
    };

    /// <summary>The orders a number of the top counts: what <see cref="EntryTally.Figure"/> says, in the words of the database.</summary>
    private static IQueryable<SiteOrderEntity> Of(IQueryable<SiteOrderEntity> entries, EntryFigure? figure, DateOnly today)
    {
        var start = Brasilia.StartOf(today);
        return figure switch
        {
            EntryFigure.Ready => Ready(entries),
            EntryFigure.Due => Owing(entries).Where(item => item.BoletoDueOn != null ? item.BoletoDueOn >= today : item.CreatedAt >= start),
            EntryFigure.Late => Owing(entries).Where(item => item.BoletoDueOn != null ? item.BoletoDueOn < today : item.CreatedAt < start),
            _ => entries,
        };
    }

    private static IQueryable<SiteOrderEntity> Ready(IQueryable<SiteOrderEntity> entries) => Of(entries, EntryGroup.Pending)
        .Where(item => item.Entry == (int)EntryStatus.Blocked || (item.Entry == (int)EntryStatus.Waiting && item.OpenedCompanyId != null));

    /// <summary>The ones that came in and have not paid; without the portal there is nothing to charge yet.</summary>
    private static IQueryable<SiteOrderEntity> Owing(IQueryable<SiteOrderEntity> entries) => entries
        .Where(item => item.Entry == (int)EntryStatus.Allowed && item.Status == (int)SiteOrderStatus.Pending && item.OpenedCompanyId != null);

    private static IOrderedQueryable<SiteOrderEntity> Sorted(IQueryable<SiteOrderEntity> found, EntryGroup? group, DateOnly today)
    {
        var start = Brasilia.StartOf(today);
        return (group switch
        {
            // the ones to decide about before the ones that only owe
            EntryGroup.Pending => found.OrderBy(item => item.Entry == (int)EntryStatus.Allowed)
                // of the ones that owe, the late ones first; of the others, who is at the door before who has no portal to come into
                .ThenBy(item => item.Entry == (int)EntryStatus.Allowed
                    ? !(item.BoletoDueOn != null ? item.BoletoDueOn < today : item.OpenedCompanyId != null && item.CreatedAt < start)
                    : item.Entry == (int)EntryStatus.Waiting && item.OpenedCompanyId == null)
                .ThenBy(item => item.Entry == (int)EntryStatus.Allowed ? item.BoletoDueOn : null)
                .ThenBy(item => item.EntryAt ?? item.CreatedAt),
            EntryGroup.Settled => found.OrderByDescending(item => item.PaidAt),
            EntryGroup.Closed => found.OrderByDescending(item => item.EntryAt ?? item.CreatedAt),
            _ => found.OrderByDescending(item => item.CreatedAt),
        }).ThenByDescending(item => item.Id);
    }

    private IQueryable<SiteOrderEntity> One(Guid id) => db.SiteOrders.Where(item => item.Id == id);
}
